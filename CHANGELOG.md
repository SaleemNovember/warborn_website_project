# Changelog

All notable changes to this project are documented here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the project uses
[Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [0.2.0] - 2026-12-11

This release is the production-readiness refactor of the API and client. It keeps
the existing pages and flows while hardening authorization, data integrity,
configuration and test coverage.

### Added

- xUnit service and integration test suites, including the authorization matrix
  and clan lifecycle, running on SQLite in-memory through `WebApplicationFactory`.
- Vitest and React Testing Library suites for the auth provider, login form,
  protected routes, keyboard member selection, clan joining and 401 handling.
- GitHub Actions CI: client lint/build/test and API restore/build/test.
- API endpoints for the current user (`GET /api/auth/me`), clan members,
  leader-only join requests, pagination/search, and ProblemDetails errors.
- Client API layer, shared query/action hooks, session refresh, protected routes,
  clan join/management wiring, and the accessibility/responsive pass.
- Repository tooling: `global.json`, `.editorconfig`, `.gitattributes`, CI, and
  this changelog.
- Documentation: rewritten README, configuration examples, migration runbook and
  security/operations runbook.

### Changed

- API controllers are thin; business rules, transactions and projections live in
  services. Clan creation is transactional and membership fields stay consistent.
- Member email addresses are normalized, passwords are validated (8–72 UTF-8
  bytes) and hashed with BCrypt.
- Clan membership, join-request and account-deletion flows enforce a single set
  of invariants and clean up related rows.
- Client requests share timeout, abort and ProblemDetails parsing behaviour;
  auth state refreshes from the server instead of relying on a stale snapshot.
- The tracked API configuration template is now `appsettings.example.json`
  (previously misspelled) with a companion `appsettings.Production.json.example`.

### Fixed

- Cross-user member updates now require self or Admin authorization.
- Deleting a leader account disbands the clan and removes pending join requests.
- Client 401 responses log out once and preserve the return path.
- Form errors are announced, linked to their fields, and the first invalid field
  receives focus.

### Security

- Auth endpoints are rate limited per IP + email and return `Retry-After`.
- Login failures share one generic message to avoid account enumeration.
- Secrets are kept out of tracked configuration; examples use placeholders only.
- Migration and secret-rotation runbooks document TLS, HSTS, CSP and incident
  procedures.

### Known limitations

- JWT signing uses a single configured key with no key identifier or overlap
  window; rotating the key signs out every session.
- Tokens are stored in `localStorage`, so a strict production CSP is required
  until cookie-based sessions are adopted.
- The rate limiter is in-memory and per API process.
- There is no health/readiness endpoint yet.

[0.2.0]: https://github.com/SaleemNovember/warborn_website_project/releases/tag/v0.2.0
