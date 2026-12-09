# POS SaaS

Multi-tenant business SaaS (inventory & accounts, laundry, retail and restaurant POS) for India and the GCC.
Modular-monolith .NET 10 API + offline-first React client. See [docs/architecture.md](docs/architecture.md).

## Prerequisites
- [.NET SDK 10](https://dotnet.microsoft.com/download) (10.0.x)
- [Node.js](https://nodejs.org/) 20.19+ / 22.12+ (developed on 24) and npm
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (PostgreSQL, integration tests)

## 1. Database
```bash
docker compose up -d          # PostgreSQL 17 on localhost:5432, db "possaas", postgres/postgres
```

## 2. API (backend/)
```bash
cd backend
dotnet tool restore           # installs the local dotnet-ef tool
dotnet restore
dotnet build
dotnet ef database update --project src/PosSaas.Infrastructure --startup-project src/PosSaas.Api
dotnet run --project src/PosSaas.Api --launch-profile http
```
API: http://localhost:5045 — try `GET /health` (includes a database check) and `GET /api/orders/ping`.
OpenAPI document (Development): http://localhost:5045/openapi/v1.json

Add a migration after changing entities:
```bash
dotnet ef migrations add <Name> --project src/PosSaas.Infrastructure --startup-project src/PosSaas.Api --output-dir Persistence/Migrations
```

Tests (integration tests start their own PostgreSQL container, so Docker must be running):
```bash
dotnet test
```

### Development seed data
In Development the API seeds these accounts at startup (`Seed` section of `appsettings.Development.json`; local-only placeholder passwords, see DECISIONS D-016):

| Login | Password | PIN | Role |
|---|---|---|---|
| `admin@businesshub.local` | `Admin@12345` | | Platform admin |
| `owner@freshmart.demo` | `Demo@12345` | | Owner of "Fresh Mart Trading" (UAE; Inventory & Accounts and Laundry active) |
| `manager@freshmart.demo` | `Demo@12345` | 1111 | Manager (all branches) |
| `rahul.cashier` | `Demo@12345` | 2222 | Cashier (head office) |
| `sara.staff` | | 3333 | Staff (Al Barsha branch; PIN only) |

### Main endpoints (Phase 1)
- Auth: `POST /api/auth/signup`, `login`, `refresh`, `logout`, `select-company`, `pin-login`; `GET /api/auth/me`, `/api/auth/pin-users`.
- Companies: `GET /api/companies/mine`, `POST /api/companies` (returns the company and a session inside it), `GET /api/companies/countries`, `/industries`.
- Company admin: `/api/branches`, `/api/staff`, `/api/roles`, `/api/modules`, `GET /api/subscription`.
- `GET /api/modules/catalogue`: every app, for a signed-in user with no company yet.
- Settings (Phase 3): `/api/settings/profile`, `/logo`, `/tax`, `/receipt`, `/numbering`, `/payment-methods`, `/india-states`; `POST /api/tax/calculate`; `PUT /api/roles/{id}/discount`.
- Customers (Phase 3): `/api/customers` (search, `lookup?phone=`, `tags`, `{id}`, `{id}/credit`, `{id}/credit-limit`).
- Inventory (Phase 4): `/api/inventory/items` (+ `search`, `lookup?barcode=`, `units`, `{id}/image`), `categories`, `brands`, `suppliers`, `purchase-orders` (+ `{id}/status`, `{id}/open-lines`), `purchase-invoices` (+ `{id}/post`, `duplicate-check`), `purchase-returns` (+ `{id}/post`), `transfers`, `adjustments` (+ `{id}/post`), `opening-stock`, `attachments`, `reports/{stock-on-hand|valuation|movement|low-stock|purchase-register|sales-register}` (`?format=csv`).
- Sales (Phase 4B): `/api/inventory/sales-invoices` (+ `{id}/post` with payments).
- Platform admin: `/api/admin/companies`, `/api/admin/stats`, `/api/admin/plans`.

A login returns a user access token in the body and the refresh token in an httpOnly cookie (`possaas_rt`, path `/api/auth`); `refresh` and `logout` read that cookie. Call `select-company` to get a company token (needed by everything under "Company admin").
- Phase 2 adds `POST /api/auth/forgot-password` (accepts any well-formed email; no email is sent yet).

## 3. Frontend (frontend/)
```bash
cd frontend
npm install
npm run dev                   # http://localhost:5173 — /api and /hubs are proxied to :5045
npm run build                 # type-check + production build
```
Open http://localhost:5173, sign up (then create your first company from the launcher), or sign in with a seed account above. "Switch user" in the sidebar opens the POS PIN screen.

## Layout
```
backend/   .NET solution (PosSaas.slnx): Api host, SharedKernel, Infrastructure,
           Core/*, Modules/* (shop), Integrations/*, tests/*
frontend/  Vite + React + TS: app/, shared/, core/, modules/, integrations/
docs/      architecture notes
```
