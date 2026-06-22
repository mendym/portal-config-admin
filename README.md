# Portal Config Admin

ASP.NET Core app that owns the merchant portal's brand configuration — colors,
taglines, logos, hostnames. The merchant portal reads from this service at
page load; staff edit via the admin UI.

This service is intentionally narrow. Everything else (users, advances,
transactions) lives on the external production server.

## What this service owns

| Owns | Doesn't own |
| --- | --- |
| Funding-entity (brand) records | Users, merchants |
| Theme tokens (colors, login copy, login stats) | Advances, transactions |
| Logo URLs, alt hostnames | Auth, authorization |

## What this service exposes

### Runtime read endpoint (called by the merchant portal)

```
GET /brand?host=<hostname>
GET /brand?slug=<slug>
```

Returns the brand JSON for a hostname (or slug). This is the only HTTP route
any other service calls.

Example:

```
GET /brand?host=fox.fundingplatform.co
→ 200
  {
    "id": "340a67ce-b063-4712-93ea-66733b9ce3dc",
    "slug": "fox",
    "name": "Fox Business Funding",
    "primaryHostname": "fox.fundingplatform.co",
    "altHostnames": ["localhost", "127.0.0.1"],
    "theme": { "navy": "#0b1f3d", "blue": "#1e55b7", "logoUrl": "...", ... },
    "supportEmail": null,
    "supportPhone": null
  }
```

### Admin UI

- `/Brands` — list of brands
- `/Brands/{id}` — edit a brand (Razor Pages form)

The admin UI talks directly to MySQL via EF Core — it does NOT call its own
`/brand` endpoint.

## Stack

- ASP.NET Core 9 (Razor Pages + Controllers)
- Entity Framework Core 9
- MySQL 8.0+ via Pomelo.EntityFrameworkCore.MySql

## Setup

### 1. MySQL database

Run the SQL files in `db/` against a MySQL 8+ server in order:

```bash
mysql -u root -p < db/001_init.sql
mysql -u root -p < db/002_seed_brands.sql
```

`001_init.sql` creates the `portal_config` database and the
`funding_entities` table. `002_seed_brands.sql` populates the two existing
brands (Fox + Redwood) exported from the current stub Postgres on 2026-06-22.
The seed is re-run-safe (uses `ON DUPLICATE KEY UPDATE`).

### 2. Configure the connection string

Edit `appsettings.json` (or set `ConnectionStrings__PortalConfigDb` in the
environment) with your MySQL credentials:

```json
"ConnectionStrings": {
  "PortalConfigDb": "Server=localhost;Port=3306;Database=portal_config;User=portal_config;Password=…;"
}
```

### 3. Configure CORS

The merchant portal calls `/brand` from a different origin, so the calling
URLs must be in `Cors:AllowedOrigins` (in `appsettings.json` or env). In
production this is the customer-facing portal hostname(s):

```json
"Cors": {
  "AllowedOrigins": [
    "https://fox.fundingplatform.co",
    "https://login.redwoodloans.com"
  ]
}
```

### 4. Run

```bash
dotnet restore
dotnet run
```

Default URL: `https://localhost:5001` (configure in `Properties/launchSettings.json`
once you've run the app once).

## Switching the merchant portal to use this service

The merchant portal (Next.js) currently fetches brand JSON from the Hono stub
at `https://api.fundingplatform.co/public/brand?host=...`. To cut over:

1. Deploy this service somewhere the portal can reach.
2. Set the portal's `NEXT_PUBLIC_BRAND_API_BASE_URL` (or equivalent) to point
   at this service.
3. The portal's `BrandProvider` already calls `GET /brand?host=...` — the
   response shape matches. No code change in the portal beyond the base URL.

## Adding a new brand

Today: insert a row in MySQL (or copy the SQL seed pattern). The admin UI
currently only supports editing existing brands.

If you need a "New brand" button in the UI, add a `/Brands/New` Razor Page
that posts to a new `OnPost` handler. Minimal change — copy the pattern from
`Pages/Brands/Edit.cshtml(.cs)`.

## Auth

**There is no admin auth yet.** Decide before exposing this beyond a trusted
network:

| Option | Notes |
| --- | --- |
| Restrict by network (VPN / internal LB) | Simplest. Fits if the team already has VPN-gated internal tooling. |
| Add ASP.NET Core Identity | Local accounts in the same MySQL DB. ~1 day of work. |
| Wire to your SSO (AAD / Google Workspace) | Single sign-on. Right answer long-term. |

The `/brand` runtime endpoint is intentionally **unauthenticated**: it's
public branding data, and the merchant portal calls it before any user has
signed in.

## Migrating data from the current Postgres stub

The seed file (`db/002_seed_brands.sql`) is a one-time export of what was in
the Postgres `funding_entities` table on 2026-06-22. If you've edited brands
in Postgres after that date and need to re-sync, regenerate the seed:

```bash
# From merchant-portal-api/
npx tsx src/scripts/dump-brands.ts > /tmp/brands.json
# Then convert /tmp/brands.json to MySQL JSON_OBJECT(…) syntax by hand or
# with a small script.
```

Better long-term: when this service is live, decommission `funding_entities`
from the Hono stub Postgres entirely — this service becomes the single
source of truth.
