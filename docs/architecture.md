# Architecture

## Product
BusinessHub: multi-tenant SaaS for small retailers and service shops in India and the GCC.
The product spec is `docs/PRODUCT_SPEC.md`, the build plan is `docs/BUILD_PROMPTS.md`, and architecture
decisions are logged in `docs/DECISIONS.md`. **Inventory & Accounts** is always on for every company (D-022);
**Laundry** is the MVP application; Retail POS, Restaurant, Waiter, Gym, Van Sales and CRM are registered
"Coming soon" stubs.

## Shape: modular monolith
One deployable ASP.NET Core API (`PosSaas.Api`) hosts every module in-process. Each module
is its own project implementing `IModule` (`Key`, `AddServices`, `MapEndpoints`) and owns its
domain, EF Core mappings, endpoints (`/api/<key>/...`) and permission keys.

| Layer | Projects | May reference |
|---|---|---|
| Shared kernel | `PosSaas.SharedKernel` | nothing |
| Infrastructure | `PosSaas.Infrastructure` | SharedKernel |
| Core | Tenancy, Identity, ModuleRegistry, Subscriptions, Catalog, Customers, Orders, Sync, Reports | SharedKernel, Infrastructure |
| Application modules | InventoryAccounts (always on), Laundry (MVP); stubs: RetailPos, Restaurant, Gym, Waiter, VanSales, Crm | + Core (stubs: SharedKernel only); never other modules |
| Integrations | ZohoCrm | + Core; never modules |
| Host | `PosSaas.Api` | everything |

Core never references application modules or integrations; extension points are interfaces in
Core that modules implement (e.g. `ICrmSync` in Customers, implemented by ZohoCrm).
Core modules may reference each other one way: Identity, ModuleRegistry and Subscriptions → Tenancy
(Tenancy defines the ports `ICompanyMembershipDirectory`, `ICompanyAppStats` / `ICompanyModuleActivator` and
`ICompanySubscriptions`, which they implement; see DECISIONS D-009).
`tests/PosSaas.UnitTests/ArchitectureTests.cs` guards these rules.

## Companies, users and tenancy
- The tenant is a **Company** (`tenancy.companies`: code, optional industry, country, currency, timezone, tax mode, status, default
  language en/ar) with **Branches**, one of which is the head office.
- One shared **PostgreSQL 17** database; each module maps its tables into its own schema.
- Every company-owned row inherits `BaseEntity` (Id, TenantId = CompanyId, CreatedAt, UpdatedAt,
  CreatedByUserId, IsDeleted). `AppDbContext` applies the **global query filter**
  `TenantId == selected company && !IsDeleted` to every `BaseEntity`, stamps TenantId, timestamps and
  CreatedByUserId in `SaveChanges`, and turns `Remove()` into a **soft delete** (DECISIONS D-005).
- Global rows (Company, User, UserCompanyMembership, ModuleDefinition) inherit `Entity` and are
  not filtered. A **User** can belong to many companies via **UserCompanyMembership** (role per
  company); **Role** / **RolePermission** are company-scoped.
- Sign-in flow: `POST /api/auth/login` → user token (no company) → `GET /api/companies/mine` →
  `POST /api/auth/select-company` → company token with `company_id` + permission claims.
- `TenantResolutionMiddleware` reads `company_id` and rejects the request (403) unless the user
  is an active member of an active company. Company-scoped endpoints require the
  `company-selected` policy.

## Applications (module registry)
- `module_definitions` is the seeded catalogue, in launcher order: inventory-accounts (always on), laundry,
  retail-pos, restaurant, waiter (requires restaurant), gym, van-sales, crm — each with i18n name/description keys,
  icon, colour, required modules (the business apps require inventory-accounts), `IsComingSoon` and `IsAlwaysOn`.
  Inventory & Accounts is active for every company and cannot be disabled (`module.always_on`); Laundry can be
  set up; the others return `409 module.coming_soon` (DECISIONS D-006, D-022).
- `company_modules` holds each company's status (no row = NotEnabled, Active, Disabled).
  `POST /api/modules/{key}/enable` checks plan and dependencies ("Requires Restaurant POS");
  `/disable` is refused while an active module depends on it.
- Every built application module's route group calls `.RequireModule(key)` (`ModuleInstalledFilter`),
  returning 403 unless that app is Active for the current company. Stub modules expose only an
  anonymous `GET /api/{key}/ping` → `{ module, availability: "ComingSoon" }`.

## Integrations: transactional outbox
Changes that must reach external systems write an `OutboxMessage` in the same transaction.
`OutboxProcessor` (a `BackgroundService`) polls the table and dispatches to integration
adapters with retries, so the POS never blocks on a third-party API.

## Real-time
SignalR hub at `/hubs/live`; connections join a `company:<id>` group. Used for kitchen
tickets, order status and sync nudges.

## Offline-first client
React + TypeScript (Vite). Local data lives in IndexedDB (Dexie); writes go to a local outbox
and the sync engine pushes/pulls against the Sync module when online. TanStack Query handles
server state, React Router lazy-loads each module's pages.

## Errors, logging, health
- Every error response is RFC 9457 problem details (`application/problem+json`) with `traceId` and
  `instance`: `GlobalExceptionHandler` for exceptions, `UseStatusCodePages` for empty 401/403/404.
  Business failures return a `Result` mapped to a problem with a machine-readable `code`.
- Serilog (configured from the `Serilog` section) with request logging.
- `GET /health` (anonymous) returns JSON with a `database` check.

## Security
JWT bearer auth. Permissions are `module.resource.action` strings (e.g. `orders.refund`,
`restaurant.kot.create`) carried as `permission` claims and declared per module in `Permissions.cs`.
