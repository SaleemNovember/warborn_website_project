# Database migration runbook

Operational procedure for applying the EF Core migrations in `WarbornWebAPI/Migrations`.
Use it for staging and production. The API tests use SQLite in-memory and are not
affected by this runbook.

## Scope

Migration history, in order:

| Migration | Purpose |
| --- | --- |
| `20260524184748_IntitialCreate` | Initial member table. |
| `20260605113030_AddClanTable` | Clan table. |
| `20260606044825_AddJoinClanRequestTable` | Join-request table. |
| `20260609031608_AddClanNameToMember` | Denormalized member clan name. |
| `20261211052953_AddClanRelationshipsAndIndexes` | Foreign keys and lookup indexes. |
| `20261211053021_ConstrainMembershipColumns` | Membership column limits and pending marker. |
| `20261211072742_AddUniquePendingJoinRequest` | One pending request per clan/member. |

The last two migrations are the risky ones. Apply them during a maintenance window
with a fresh backup, and never combine them into one ad-hoc script.

## 1. Prepare

1. Announce the maintenance window and stop writes to the API (stop all API
   instances or take the service out of the load balancer).
2. Confirm the target database and connection string. Run every command from the
   repository root unless stated otherwise.
3. Install the EF tool if needed:

   ```bash
   dotnet tool install --global dotnet-ef
   ```

4. Record the currently applied migrations:

   ```bash
   cd WarbornWebAPI
   dotnet ef migrations list
   ```

## 2. Back up

Take a logical backup before touching the schema. Keep it outside the repository.

```bash
mysqldump --single-transaction --routines --triggers \
  --host="$DB_HOST" --user="$DB_USER" --password \
  warborn_web_db > "warborn_web_db_$(date +%Y%m%d_%H%M%S).sql"
```

Verify the dump is non-empty and can be read before continuing. Test the restore
on a staging copy if the migration is new.

## 3. Pre-flight data checks

These queries must return **no rows** before applying the relationship/constraint
migrations. Fix the data first; do not delete rows blindly.

```sql
-- Members pointing at a missing clan.
SELECT m.Id, m.Name, m.ClanId
FROM Members m LEFT JOIN Clans c ON c.Id = m.ClanId
WHERE m.ClanId IS NOT NULL AND c.Id IS NULL;

-- Clans whose leader is missing.
SELECT c.Id, c.Name, c.LeaderId
FROM Clans c LEFT JOIN Members m ON m.Id = c.LeaderId
WHERE m.Id IS NULL;

-- Join requests pointing at a missing clan or member.
SELECT j.Id, j.ClanId, j.MemberId, j.Status
FROM JoinClanRequests j
LEFT JOIN Clans c ON c.Id = j.ClanId
LEFT JOIN Members m ON m.Id = j.MemberId
WHERE c.Id IS NULL OR m.Id IS NULL;

-- Stored ClanName does not match the clan row.
SELECT m.Id, m.Name, m.ClanName, c.Name AS ActualClanName
FROM Members m JOIN Clans c ON c.Id = m.ClanId
WHERE m.ClanName <> c.Name OR m.ClanName IS NULL;

-- Values that will violate the new column limits.
SELECT Id, Name FROM Members WHERE CHAR_LENGTH(Name) > 50;
SELECT Id, Email FROM Members WHERE CHAR_LENGTH(Email) > 254;
SELECT Id FROM Clans WHERE CHAR_LENGTH(Name) > 50;

-- Duplicate pending requests (must be resolved before the unique index).
SELECT ClanId, MemberId, COUNT(*) AS PendingCount
FROM JoinClanRequests
WHERE Status = 'Pending'
GROUP BY ClanId, MemberId
HAVING COUNT(*) > 1;
```

Cleanup order:

1. Repair `Members.ClanName` from the matching `Clans.Name`.
2. Repoint or clear invalid `Members.ClanId`.
3. Delete orphan join requests and reject duplicate pending rows (keep one).
4. Resolve leaderless clans by promoting a member or disbanding the clan.

Do not let EF cascade-delete a clan as a shortcut.

## 4. Apply

Preferred path:

```bash
cd WarbornWebAPI
dotnet ef database update
```

For environments where the DBA runs SQL instead of the EF tool, generate an
idempotent script and review it first:

```bash
cd WarbornWebAPI
dotnet ef migrations script --idempotent --output migrate.sql
```

Apply it with the MySQL client (from the `WarbornWebAPI` directory):

```bash
mysql --host="$DB_HOST" --user="$DB_USER" --password warborn_web_db < migrate.sql
```

If the schema already exists but `__EFMigrationsHistory` is empty, stop. Baseline
the history table manually only after reviewing the schema; running `database update`
against a non-empty unmanaged schema can fail or duplicate objects.

## 5. Verify

1. Confirm the migration list is current:

   ```bash
   cd WarbornWebAPI
   dotnet ef migrations list
   ```

2. Re-run the invariant queries:

   ```sql
   -- Every clan leader exists and is a leader member of that clan.
   SELECT c.Id, c.LeaderId, m.ClanId, m.ClanRole
   FROM Clans c LEFT JOIN Members m ON m.Id = c.LeaderId
   WHERE m.Id IS NULL OR m.ClanId <> c.Id OR m.ClanRole <> 'Leader';

   -- Every member's stored clan name matches the clan row.
   SELECT m.Id, m.ClanName, c.Name
   FROM Members m LEFT JOIN Clans c ON c.Id = m.ClanId
   WHERE (m.ClanId IS NULL AND m.ClanName IS NOT NULL)
      OR (m.ClanId IS NOT NULL AND (c.Id IS NULL OR m.ClanName <> c.Name));

   -- No join request references a missing clan or member.
   SELECT j.Id
   FROM JoinClanRequests j
   LEFT JOIN Clans c ON c.Id = j.ClanId
   LEFT JOIN Members m ON m.Id = j.MemberId
   WHERE c.Id IS NULL OR m.Id IS NULL;

   -- At most one pending request per clan/member.
   SELECT ClanId, MemberId
   FROM JoinClanRequests
   WHERE Status = 'Pending'
   GROUP BY ClanId, MemberId
   HAVING COUNT(*) > 1;
   ```

All queries must return zero rows.

3. Start one API instance and run smoke checks:

   - `POST /api/auth/login` with a test account.
   - `GET /api/members` and `GET /api/clans`.
   - `GET /api/clans/{id}/members` for a clan with a roster.

4. Re-enable traffic and monitor logs for database errors.

## 6. Roll back

### EF rollback

Target the migration immediately before the one you want to remove. For example,
to roll back `AddUniquePendingJoinRequest`:

```bash
cd WarbornWebAPI
dotnet ef database update 20261211053021_ConstrainMembershipColumns
```

To roll back the last three migrations (unique pending request, column constraints
and clan relationships), target `20260609031608_AddClanNameToMember`. Remember that
`Down` migrations can fail or lose data when rows violate the restored schema; run
the pre-flight checks again after any rollback and before re-applying.

For a complete reset, `dotnet ef database update 0` reverses every migration. This
is destructive and only appropriate for a disposable database.

### Backup restore

Restore the dump when a rollback is unsafe or the schema/data is inconsistent:

```bash
mysql --host="$DB_HOST" --user="$DB_USER" --password \
  warborn_web_db < warborn_web_db_YYYYMMDD_HHMMSS.sql
```

After restoring, redeploy the application version that matches the restored schema,
verify the invariant queries and repeat the smoke checks.

## 7. Post-incident notes

- Keep the backup and the generated migration script with the release record.
- Record the applied migration IDs and the rollback point used.
- If a migration had to be fixed manually, generate a new migration instead of
  editing an already-applied migration.
- Revisit `Members.ClanName` removal only in a later major release, after one
  release of stable behavior.
