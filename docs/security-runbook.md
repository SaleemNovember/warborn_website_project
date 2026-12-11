# Security and operations runbook

Deployment guidance for secrets, TLS and browser security headers. The API does not
yet add these headers itself; configure them at the reverse proxy or hosting
platform in front of the API and the built client.

## Current security posture

- Authentication uses a 7-day HMAC-SHA256 JWT signed with `Jwt:Key`.
- The client stores the token in `localStorage`.
- Auth endpoints are rate limited in memory per IP + email.
- Account and clan operations enforce object-level authorization in the API.
- Secret values must never be committed. `appsettings.json`,
  `appsettings.Production.json` and `WarbornWebClient/.env` are git-ignored.

## Secrets

| Secret | Where it is read | Notes |
| --- | --- | --- |
| `ConnectionStrings:DefaultConnection` | API | Database user should have only the privileges the app needs. |
| `Jwt:Key` | API | At least 32 random bytes; unique per environment. |

Local development can use user secrets:

```bash
cd WarbornWebAPI
dotnet user-secrets init
dotnet user-secrets set "Jwt:Key" "$(openssl rand -base64 48)"
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Port=3306;Database=warborn_web_db;User=warborn;Password=..."
```

Production must inject secrets through the platform secret store or environment
variables. ASP.NET Core maps `__` to `:`:

```text
Jwt__Key=<secret>
Jwt__Issuer=warborn-api
Jwt__Audience=warborn-client
ConnectionStrings__DefaultConnection=<secret>
AllowedOrigins=https://www.example.com
```

The application currently does not validate key length or entropy at startup.
Make key strength a deployment check until that validation is added in code.

### JWT key rotation

Rotating the key invalidates every issued token; there is no `kid`, overlap window
or server-side session store.

1. Generate a new key (`openssl rand -base64 48`) in the secret store.
2. Announce that users will be signed out after the deployment.
3. Update `Jwt__Key` for every API instance and restart/redeploy them together.
   Requests served by an old instance during a partial rollout will reject tokens
   signed by the new key, so avoid long mixed-version windows.
4. Confirm an old token returns `401` and a fresh login succeeds.
5. Keep the previous key only long enough to complete the rollout; then delete it.

Emergency rotation (suspected leak):

1. Rotate `Jwt:Key` immediately to invalidate all sessions.
2. Rotate the database credentials if they may have been exposed; update the
   connection secret and restart the API.
3. Review API logs for unusual authentication or clan-management activity. The
   application does not log request bodies or tokens; do not add them.
4. Notify affected operators and record the incident timeline.

### Database credential rotation

1. Create a replacement user with the same minimal privileges.
2. Update the connection secret and restart one instance; verify login and reads.
3. Roll out to the remaining instances.
4. Drop the old user after the rollback window.

## TLS and HTTP headers

Terminate TLS at the proxy and never expose plain HTTP to the internet. Example
nginx front for the API:

```nginx
server {
    listen 80;
    server_name api.example.com;
    return 301 https://$host$request_uri;
}

server {
    listen 443 ssl http2;
    server_name api.example.com;

    ssl_certificate     /etc/letsencrypt/live/api.example.com/fullchain.pem;
    ssl_certificate_key /etc/letsencrypt/live/api.example.com/privkey.pem;

    add_header Strict-Transport-Security "max-age=31536000; includeSubDomains" always;
    add_header X-Content-Type-Options "nosniff" always;
    add_header Referrer-Policy "strict-origin-when-cross-origin" always;
    add_header Permissions-Policy "camera=(), microphone=(), geolocation=()" always;

    location / {
        proxy_pass http://127.0.0.1:5090;
        proxy_set_header Host $host;
        proxy_set_header X-Forwarded-For $proxy_add_x_forwarded_for;
        proxy_set_header X-Forwarded-Proto $scheme;
    }
}
```

Set the same HSTS policy only after HTTPS is verified for all subdomains. If TLS is
terminated by a cloud load balancer, enable its HTTPS redirect and HSTS features
instead of duplicating them in the app.

## Content Security Policy

Because the JWT lives in `localStorage`, any script injection can read it. A strict
CSP is part of the authentication threat model. Apply this at the static host or
proxy serving the client, not in Vite's development server:

```text
Content-Security-Policy:
  default-src 'self';
  script-src 'self';
  style-src 'self' 'unsafe-inline';
  img-src 'self' data:;
  font-src 'self';
  connect-src 'self' https://api.example.com;
  frame-ancestors 'none';
  base-uri 'self';
  form-action 'self';
```

Adjust `connect-src` to the deployed API origin if the client and API are on
different hosts. `style-src 'unsafe-inline'` is currently needed by inline styles;
remove it if the styling architecture later permits. Keep `script-src` free of
`unsafe-inline` and `unsafe-eval` in production. Test the policy on staging with the
browser console before enforcing it.

Recommended companion headers:

- `X-Content-Type-Options: nosniff`
- `Referrer-Policy: strict-origin-when-cross-origin`
- `Permissions-Policy` with unused browser features disabled
- `X-Frame-Options: DENY` (or rely on `frame-ancestors 'none'`)

## CORS and host filtering

- `AllowedOrigins` must be the exact scheme + host + port of the client. Do not use
  `*` for a deployed client.
- Keep `AllowedHosts` limited to the API hostname in production.
- Swagger is only enabled when `ASPNETCORE_ENVIRONMENT=Development`; do not expose
  the development environment publicly.

## Deployment checks

- [ ] TLS certificate valid; HTTP redirects to HTTPS; HSTS enabled.
- [ ] Secret store contains strong, unique database and JWT values.
- [ ] `Jwt:Key` is at least 32 random bytes and differs from the example file.
- [ ] `AllowedOrigins` and `AllowedHosts` match production.
- [ ] CSP and companion headers verified on the built client.
- [ ] Database backup taken and the [migration runbook](migration-runbook.md) followed.
- [ ] API logs exclude tokens, passwords and request bodies.
- [ ] Rate-limit storage is planned for multi-instance deployments.
