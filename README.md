# Warborn Website

Version **0.2.0** · [Changelog](CHANGELOG.md)

Mount & Blade Bannerlord Asia community website: a React/Vite client and an
ASP.NET Core Web API backed by MySQL.

## Stack

| Part | Technology |
| --- | --- |
| Client | React 19, Vite 8, plain CSS |
| API | ASP.NET Core 10, EF Core 9, Pomelo MySQL provider |
| Database | MySQL 8.0+ |
| Tests | xUnit + WebApplicationFactory (SQLite in-memory), Vitest + React Testing Library |
| CI | GitHub Actions (`.github/workflows/ci.yml`) |

## Requirements

- **.NET SDK 10** (`global.json` pins `10.0.100` with `latestFeature`)
- **Node.js `^20.19.0` or `>=22.12.0`** (Vite 8 requirement; Node 22/24 recommended)
- **MySQL 8.0+**
- `dotnet-ef` CLI tool for migrations:
  `dotnet tool install --global dotnet-ef`

## Quick start

### 1. Clone the repository

```bash
git clone https://github.com/SaleemNovember/warborn_website_project.git
cd warborn_website_project
```

### 2. API and database

1. Create the database (UTF-8 is required for member and clan names):

   ```sql
   CREATE DATABASE warborn_web_db
     CHARACTER SET utf8mb4
     COLLATE utf8mb4_unicode_ci;
   ```

2. Create the local configuration file from the example:

   ```powershell
   Copy-Item WarbornWebAPI/appsettings.example.json WarbornWebAPI/appsettings.json
   ```

   ```bash
   cp WarbornWebAPI/appsettings.example.json WarbornWebAPI/appsettings.json
   ```

3. Edit `WarbornWebAPI/appsettings.json`:

   - `ConnectionStrings:DefaultConnection` — your MySQL host, database, user and password.
   - `Jwt:Key` — at least 32 random bytes; never reuse the example value.
     Generate one with `openssl rand -base64 48`.
   - `Jwt:Issuer` / `Jwt:Audience` — keep both API and client values in sync if you change them.
   - `AllowedOrigins` — the exact client origin, for example `http://localhost:5173`.

4. Apply migrations and start the API:

   ```bash
   cd WarbornWebAPI
   dotnet ef database update
   dotnet run --urls http://localhost:5090
   ```

   `launchSettings.json` is not committed, so set `ASPNETCORE_ENVIRONMENT=Development`
   if you want Swagger at `http://localhost:5090/swagger`.

### 3. Client

```bash
cd WarbornWebClient
cp .env.example .env      # optional; the defaults below are already correct locally
npm ci
npm run dev
```

Open `http://localhost:5173`. Vite proxies `/api` to `http://localhost:5090`, so the
default `VITE_API_BASE=/api` works without CORS changes in development.

### 4. First account and administrator

Register through the client. New accounts receive the `User` role. To promote an
account in a development database:

```sql
UPDATE Members SET Role = 'Admin' WHERE Email = 'you@example.com';
```

Sign out and back in so the new role is included in the JWT.

## Configuration

### API (`appsettings.json` / environment variables)

| Key | Required | Purpose |
| --- | --- | --- |
| `ConnectionStrings:DefaultConnection` | Yes | MySQL connection string. |
| `Jwt:Key` | Yes | HMAC-SHA256 signing key; use at least 32 random bytes. |
| `Jwt:Issuer` | Yes | Token issuer; must match the API validation settings. |
| `Jwt:Audience` | Yes | Token audience; must match the API validation settings. |
| `AllowedOrigins` | Yes | Exact client origin allowed by CORS. |
| `AllowedHosts` | No | Host filtering; defaults to `*`. |
| `Logging:LogLevel:*` | No | Standard ASP.NET Core logging levels. |

Notes:

- Tokens currently expire after **7 days**. There is no refresh-token flow and no
  `Jwt:ExpiryDays` setting yet; rotating `Jwt:Key` invalidates every existing session.
- The MySQL server version is auto-detected when the API connects; there is no
  separate `Database:ServerVersion` setting.
- Environment variables override JSON. Use `__` for nesting, for example
  `ConnectionStrings__DefaultConnection` and `Jwt__Key`.
- Never commit `appsettings.json` or `appsettings.Production.json`. Use
  `dotnet user-secrets` locally and your platform's secret store in production.

### Client (`.env`)

| Key | Default | Purpose |
| --- | --- | --- |
| `VITE_API_BASE` | `/api` | API base URL. Use `/api` behind the dev proxy or the deployed API URL. |
| `VITE_API_TIMEOUT_MS` | `15000` | Request timeout in milliseconds. |

`VITE_*` values are compiled into the client bundle. Do not put secrets in them.

## Project structure

```text
.
├─ WarbornWebAPI/               ASP.NET Core API
│  ├─ Controllers/              Thin HTTP endpoints
│  ├─ Services/                 Business rules and transactions
│  ├─ Data/                     AppDbContext and configurations
│  ├─ DTOs/                     Request/response contracts
│  ├─ Models/                   EF entities
│  ├─ Migrations/               EF Core migrations
│  └─ appsettings.example.json  Local configuration template
├─ WarbornWebAPI.Tests/         xUnit service and integration tests
├─ WarbornWebClient/            React/Vite client
│  ├─ src/api/                  Fetch wrapper and resource clients
│  ├─ src/context/              Authentication provider
│  ├─ src/pages/                Home, members and clans
│  └─ src/test/                 Vitest/RTL tests
├─ docs/                        Migration and security runbooks
└─ .github/workflows/ci.yml     Build, lint and test pipeline
```

## API overview

All routes are prefixed with `/api`. Authentication uses a bearer JWT in the
`Authorization` header. Errors are returned as ProblemDetails.

| Method | Route | Access | Notes |
| --- | --- | --- | --- |
| POST | `/auth/register` | Anonymous | Name (max 50), email, password (8–72 UTF-8 bytes). |
| POST | `/auth/login` | Anonymous | Returns the JWT plus the current profile. |
| GET | `/auth/me` | Authenticated | Refreshes the current profile. |
| DELETE | `/auth/delete` | Authenticated | Deletes the account; a leader's clan is disbanded. |
| GET | `/members` | Anonymous | Optional `page`, `pageSize` (max 100), `search`. |
| GET | `/members/{id}` | Anonymous | Public member profile. |
| PUT | `/members/{id}` | Self or Admin | Body contains only `duelRank`. |
| GET | `/clans` | Anonymous | Optional pagination and search over name/description. |
| GET | `/clans/{id}` | Anonymous | Clan details. |
| GET | `/clans/{id}/members` | Anonymous | Clan roster. |
| GET | `/clans/{id}/join-requests` | Clan leader | Pending requests only. |
| POST | `/clans/create` | Authenticated, clanless | Creates the clan and makes the caller leader. |
| POST | `/clans/{id}/join` | Authenticated | Creates a pending join request. |
| POST | `/clans/{id}/accept/{memberId}` | Clan leader | Accepts a pending request. |
| POST | `/clans/{id}/reject/{memberId}` | Clan leader | Rejects a pending request. |
| POST | `/clans/{id}/kick/{memberId}` | Clan leader | Removes a member. |
| POST | `/clans/{id}/leave` | Clan member | Leaders must transfer or disband first. |
| POST | `/clans/{id}/transfer/{memberId}` | Clan leader | Swaps leader/militia roles. |
| DELETE | `/clans/{id}` | Clan leader | Disbands the clan and clears members/requests. |

Without `page` or `pageSize`, the member and clan list endpoints return the legacy
array. Supplying either returns `{ items, page, pageSize, totalCount }`.

Register and login are rate limited to **5 attempts per minute per IP + email**;
rejected requests return `429` with `Retry-After`.

## Development checks

Run these before opening a pull request:

```bash
# API
dotnet restore WarbornWebAPI/WarbornWebAPI.slnx
dotnet build WarbornWebAPI/WarbornWebAPI.slnx --no-restore
dotnet test WarbornWebAPI.Tests/WarbornWebAPI.Tests.csproj

# Client
cd WarbornWebClient
npm ci
npm run lint
npm run build
npm test
```

The API tests use SQLite in-memory and do not need MySQL, Docker or a pre-existing
database. `dotnet ef migrations list` should match the migrations in the repository.

## Troubleshooting

| Symptom | Check |
| --- | --- |
| `Unable to connect to any of the specified MySQL hosts` | MySQL is running; database exists; credentials and `DefaultConnection` are correct. |
| Client requests fail with 404/network errors | API is running on port 5090; Vite proxy target in `vite.config.js` is unchanged. |
| CORS error in the browser | `AllowedOrigins` exactly matches the client origin **including scheme and port**. |
| Login returns `401` after a key change | Existing tokens are invalid after a `Jwt:Key` rotation; sign in again. |
| `dotnet ef` is not recognized | Install the tool and reopen the shell so its path is refreshed. |
| Port already in use | Start the API with a different `--urls` value and update the Vite proxy. |
| Password rejected | Password must be 8–72 UTF-8 bytes. |
| Migration fails on dirty data | Run the pre-flight checks in [docs/migration-runbook.md](docs/migration-runbook.md). |

## Production checklist

- [ ] Generate a unique `Jwt:Key` (32+ random bytes) per environment and store it
      outside the repository. Follow the [security runbook](docs/security-runbook.md).
- [ ] Keep `appsettings.json` and `appsettings.Production.json` untracked; inject
      secrets through environment variables or the platform secret store.
- [ ] Set `AllowedOrigins` to the exact production client origin and `AllowedHosts`
      to the API host.
- [ ] Terminate TLS at the reverse proxy, redirect HTTP to HTTPS and enable HSTS.
- [ ] Apply the CSP and security-header baseline from the security runbook.
- [ ] Back up the database and follow the [migration runbook](docs/migration-runbook.md)
      before applying migrations.
- [ ] Build the client with `npm ci && npm run build`; serve `dist/` with an SPA
      fallback to `index.html`.
- [ ] Publish the API with `dotnet publish WarbornWebAPI/WarbornWebAPI.csproj -c Release`.
- [ ] Set `ASPNETCORE_ENVIRONMENT=Production`; Swagger is only enabled in Development.
- [ ] Plan rate-limit storage for multi-instance deployments (the current limiter is
      in-memory and per process).
- [ ] Create the release tag (`v0.2.0`) after merging the release commit.
