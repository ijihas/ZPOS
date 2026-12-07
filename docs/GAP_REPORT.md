# Gap report: existing skeleton vs `PRODUCT_SPEC.md`

Written in Phase 0 (7 Dec 2026), after reviewing `backend/` and `frontend/` against the whole spec.
Section numbers refer to `docs/PRODUCT_SPEC.md`; phase numbers refer to `docs/BUILD_PROMPTS.md`.

Status key: ✅ matches · 🔧 fixed in Phase 0 · ⚠️ conflicts with the spec (fix planned) · ❌ missing (planned).

---

## 1. Summary

The skeleton has the right **shape**: a modular monolith, one PostgreSQL database, company-scoped rows with
global query filters, `IModule`, a module registry with a "module is active" guard, an outbox and SignalR.
The frontend has the launcher, i18n (en/ar, RTL), TanStack Query, Dexie and the compact design scale.

The project is still a skeleton. Almost every **feature** in sections 4–6 is missing.

Phase 0 fixed these structural conflicts:
- Laundry is now the only buildable module; the other six are "Coming soon" stubs.
- `BaseEntity` gained `CreatedByUserId` and `IsDeleted`, the global filter now hides soft-deleted rows, and deleting a row soft-deletes it.
- Added Serilog, problem-details exception handling and a `/health` check that tests the database.
- The architecture rules now have tests.

Two conflicts are only recorded here; they are rebuilt in later phases:
- **Create-company form.** It must become a single business-type choice plus country, currency, timezone and tax number. Phase 1 does the API, Phase 2 the UI.
- **Plans.** The fixed `SubscriptionPlan` enum must become the Plan entity. Phase 1.

---

## 2. Architecture rules (section 3)

| # | Rule | Status | Notes |
|---|---|---|---|
| 3.1 | Modular monolith, one API, one DB; SharedKernel / Infrastructure / Core / Modules / Integrations | ✅ | `backend/src/{PosSaas.SharedKernel, PosSaas.Infrastructure, Core/*, Modules/*, Integrations/*}`, host `PosSaas.Api`. |
| 3.2 | Dependency direction | 🔧 | Already held. Phase 0 added tests for every rule in `ArchitectureTests`: Infrastructure → SharedKernel only; Modules never reference other Modules or Integrations; Integrations never reference Modules; stubs reference SharedKernel only. Core → Core one-way references (Identity, ModuleRegistry → Tenancy) are allowed, see DECISIONS D-003. |
| 3.3 | Shared DB, `BaseEntity.TenantId`, global filters, users not tenant-scoped | 🔧 | `TenantId` filter existed. Phase 0 added `CreatedByUserId`, `IsDeleted`, the combined `TenantId + !IsDeleted` filter and soft delete in `SaveChanges`. `User`, `Company`, `UserCompanyMembership` and `ModuleDefinition` are global (`Entity`). |
| 3.4 | `IModule` + "module active" filter | ✅ | `IModule`, `ModuleInstalledFilter` / `.RequireModule(key)` (Laundry). Stubs expose only an anonymous `/api/{key}/ping`. |
| 3.5 | Transactional outbox | ✅ (skeleton) | `OutboxMessage` + `OutboxProcessor` exist; no dispatchers yet (notifications in Phase 6). |
| 3.6 | Money as `decimal`; prices 2 dp, costs 4 dp; currency per company | ⚠️ | Backend uses `decimal` / `numeric(18,2)`. No cost fields exist yet, and there is no `Company.Currency` (Phase 1). **Frontend** `shared/utils/money.ts` converts to minor units with JS numbers; replace it with server totals + `Intl` formatting by company currency (Phase 3/5). |
| 3.7 | Server is the source of truth for prices/tax/totals | ❌ | No pricing yet (Phases 3–5). The frontend mock data layer computes nothing money-related. |
| 3.8 | Client-generated UUIDs; idempotent sync | ⚠️ | Ids are `Guid.CreateVersion7()` with `ValueGeneratedNever`, so client ids are accepted. `Sync` module is a ping stub; Dexie `outbox`/`syncEngine` are skeletons (Phase 8). |
| 3.9 | Audit log for sensitive actions | ❌ | No `AuditLog` entity (Phase 1). `CreatedByUserId` now records who created each company-owned row. |
| 3.10 | No business logic in endpoints | ⚠️ | `ModuleService` follows the rule. `IdentityEndpoints` (register/login) and `TenancyEndpoints.CreateCompany` contain logic inline; Phase 1 rewrites both and must move it into handlers. |

## 3. Accounts, companies, branches (section 4)

| Spec item | Status | Notes |
|---|---|---|
| 4.1 Sign-up fields (name, email, phone, password, language) | ⚠️ | `POST /api/auth/register` takes email, display name and password only (Phase 1 `/signup`). |
| 4.1 First company + **head office auto-created** | ✅ / ⚠️ | `POST /api/companies` creates the company, a head-office branch and the Owner membership. It does not enable the module or start a trial (Phase 1). |
| 4.1 **Create-company form** | ⚠️ **Conflict** | Frontend `CreateCompanyModal` lets the user tick **several apps** and asks only for a name. The spec requires a **single business type**: Laundry selectable, Supermarket/Restaurant/Gym/Van Sales shown "Coming soon". It also needs **country** (India/UAE/KSA/Qatar/Oman/Kuwait/Bahrain), **currency** (auto from country, editable), **timezone** and **tax registration no.** (optional). The module matching the business type is enabled automatically. The API part is Phase 1, the form Phase 2. Phase 0 leaves the form unchanged. |
| 4.2 User | ⚠️ | Has Email, DisplayName (→ FullName), PasswordHash, IsActive (→ Status). Missing Phone, PreferredLanguage, IsPlatformAdmin. |
| 4.2 Company | ⚠️ | Missing Country, Currency, Timezone, TaxRegistrationNo, TaxMode, CreatedByUserId. Has a `Plan` enum column that Phase 1 replaces. `BusinessType` enum (Retail, RetailAndDistribution, Restaurant, Laundry, Gym, Other) should become Laundry, Supermarket, Restaurant, Gym, VanSales. |
| 4.2 Branch | ⚠️ | Has Name, Code, IsHeadOffice. Missing Address, Phone, Status. "Exactly one head office" is enforced by a partial unique index. |
| 4.2 UserCompanyMembership | ⚠️ | Missing AllBranches; `UserBranchAccess` missing. |
| 4.2 Role / RolePermission | ⚠️ | Company-scoped, `"*"` wildcard. Only Owner is seeded; Manager, Cashier, Waiter and Staff are missing. |
| 4.2 CompanyModule | ✅ | CompanyId (TenantId), ModuleKey, Status (NotEnabled/Active/Disabled), EnabledAt. |
| 4.3 Permission strings + permission policies | ⚠️ | Keys are declared per module (`Permissions.cs`) and put into the token as `permission` claims. There are no permission-based authorization policies, branch access checks or head-office visibility yet. |
| 4.4 JWT 15 min + rotating refresh 30 days | ❌ | Single access token (60 min; 480 min in dev). No refresh tokens. |
| 4.4 POS PIN login (hashed, lockout after 5) | ❌ | |
| 4.4 select-company with allowed branches | ⚠️ | Token has `company_id` + permissions; `branch_id` is never issued (TODO in `TenantResolutionMiddleware`). |
| 4.5 Platform super-admin | ❌ | Phase 1 (API) / Phase 9 (UI). |
| 4.6 **Plans** | ⚠️ **Conflict** | Fixed enum `SubscriptionPlan { Free, Basic, Pro, Enterprise }` on `Company`, used by `ModuleDefinition.MinimumPlan` / `ModuleRules`. The frontend mock uses "Professional" (backend uses `Pro`). The spec requires a **Plan** entity (Name, MaxBranches, MaxUsers, AllowedModuleKeys, MonthlyPrice per currency) and **CompanySubscription** (Trial/Active/PastDue/Cancelled, dates). New companies start a **14-day trial**, and branch/user/module limits are enforced. **Recorded only; rebuilt in Phase 1.** |

## 4. Shared platform features (section 5)

| Spec item | Status | Notes |
|---|---|---|
| 5.1 Company settings | ❌ | Phase 3. |
| 5.2 Tax engine (GST / VAT) | ❌ | Phase 3. |
| 5.3 Document numbering | ❌ | Phase 3. |
| 5.4 Customers + credit (khata) | ⚠️ | `Customer` placeholder (Name, Phone, Email). Needs unique phone per company, addresses, GSTIN/TRN, tags, ledger (Phase 3). `ICrmSync` extension point exists for Zoho. |
| 5.5 Payments | ❌ | Phase 5. |
| 5.6 Discounts | ❌ | Phase 5. |
| 5.7 Shifts / day-end | ❌ | Phase 7. |
| 5.8 Receipts, A4 invoice, WhatsApp link, tag labels | ❌ | Phase 5–6. |
| 5.9 Hardware (wedge scanner, browser print) | ❌ | Phase 5–6. |
| 5.10 Notifications via SignalR | ⚠️ | Hub `/hubs/live` with `company:{id}` groups exists; no notification entity or bell data (the launcher bell count is mock). |
| 5.11 Reports and dashboards | ⚠️ | Launcher UI exists on mock data. `Reports` core module is a ping stub with a `SavedReport` placeholder. |
| 5.12 Inventory | ⚠️ | Not needed for Laundry. `Catalog.Product` is a placeholder for the later Supermarket inventory. |
| 5.13 Localization | ✅ / ⚠️ | Frontend: en/ar JSON, RTL via `dir`, logical Tailwind classes, `Intl` date. Backend messages are English strings, with no resource files yet (Phase 1+). No company timezone yet. |
| 5.14 Offline / PWA | ❌ | Dexie, outbox and sync-engine skeletons only; no manifest/service worker (Phase 8). |

## 5. Laundry module (section 6)

| Spec item | Status | Notes |
|---|---|---|
| Module registered, guarded, enable-able | ✅ | `PosSaas.Modules.Laundry` with `/api/laundry/ping` behind `RequireModule("laundry")`; the only module that is not "Coming soon". |
| 6.1 Price list | ❌ | Phase 4. |
| 6.2 Order intake / POS | ❌ | `LaundryOrder` placeholder (TicketNumber, Status, DueAt) to be replaced in Phase 5. |
| 6.3–6.5 Lifecycle, screens, permissions | ❌ / ⚠️ | Phase 6. Permission keys are partly declared and will be aligned with 6.5. |

## 6. Later-phase modules (section 7)

| Module | Before Phase 0 | After Phase 0 |
|---|---|---|
| Supermarket, Restaurant, Gym, Waiter, Van Sales, CRM | Full module projects with placeholder entities and tables (`barcodes`, `kots`, `tables`, `members`, `waiter_orders`, `routes`, `leads`), endpoints behind `RequireModule`, and enable-able through the registry | 🔧 **Stubs**: only `XxxModule.cs` + `Permissions.cs`, reference SharedKernel only, anonymous `GET /api/{key}/ping` → `{ module, availability: "ComingSoon" }`. Catalogue rows have `IsComingSoon = true`; enabling one returns `409 module.coming_soon`. The tables are dropped by migration `BaseEntityAuditSoftDeleteAndStubModules`, which also disables any rows enabled during prototyping. Waiter still declares `requires: restaurant`. |
| Zoho CRM integration | Project with `ZohoCrmConnection` placeholder | Unchanged (integrations are section 7 "Integrations"; kept as the outbox adapter example). |

## 7. Design and frontend (section 8)

| Spec item | Status | Notes |
|---|---|---|
| Compact scale, colours, radii | ✅ | Done in the earlier compact pass (body 13 px, top bar 56 px, buttons 36 px, grid gap 16 px, tokens in `index.css`). |
| Motion respects reduced motion | ✅ | `useReducedMotion` in launcher components and `Modal`. |
| Logical Tailwind classes / RTL | ✅ | Launcher and shared UI use `ms/me/ps/pe/start/end`; checked at 1366 px in Arabic. |
| Launcher module cards: Active / Not enabled / **Coming soon** | ⚠️ | The launcher now shows **only enabled apps** and has no "Coming soon" state; the mock company shows Supermarket/Restaurant/Van Sales as active. Phase 2 must add a Coming-soon state, as the API now returns `isComingSoon`. |
| Mock data layer | ⚠️ | `core/dashboard/data/*` is a mock; Phase 2 replaces it with the API. |
| Old scaffold routes | ⚠️ | `app/modules.ts`, `modules/supermarket`, `modules/restaurant` (incl. kitchen/waiter pages) and the `AdminLayout` sidebar are pre-spec scaffolding. Phase 2 removes or replaces them with the module-driven sidebar. They are harmless placeholders until then. |
| POS touch targets (44 px) and shortcuts | ❌ | Phase 5. |
| Auth screens, onboarding, route guards, toasts, forms (react-hook-form + zod) | ❌ | Phase 2 (`/login` is a placeholder page). |

## 8. Non-functional requirements (section 9)

| Spec item | Status | Notes |
|---|---|---|
| Isolation tested | ✅ | `TenantIsolationTests`; plus soft-delete/audit tests in Phase 0. Phase 1 adds HTTP-level "user of A cannot read B". |
| Indexes on TenantId + filters | ✅ (partial) | `TenantId` index on every BaseEntity; filter indexes come with each feature. |
| Hashed passwords | ✅ | ASP.NET Core Identity `PasswordHasher<User>`. |
| Rate-limited login, refresh rotation | ❌ | Phase 1. |
| CORS locked to frontend origin | ❌ | No CORS policy yet (dev uses the Vite proxy). Add when the frontend calls the API directly (Phase 2). |
| Secrets from configuration / user-secrets | ⚠️ | `appsettings*.json` contain **placeholder** JWT keys and the local docker Postgres password. Move real values to user-secrets or environment variables before any non-local deployment. |
| Soft delete for master data; orders never hard-deleted | 🔧 | Any `Remove()` of a `BaseEntity` becomes `IsDeleted = true`. Cancel/void with reason comes with orders (Phase 5–6). |
| Structured logging (Serilog) | 🔧 | `Serilog.AspNetCore`, configured from the `Serilog` section, with request logging. |
| Health endpoint | 🔧 | `GET /health` (anonymous) → JSON with a `database` check (`AddDbContextCheck<AppDbContext>`). |
| Global exception handler with problem details | 🔧 | `GlobalExceptionHandler` (`IExceptionHandler`) + `UseStatusCodePages`. Every error (500, 400 bad JSON, 401, 403, 404) is `application/problem+json` with `traceId` and `instance`. Exception text only in Development. |
| Tests per module | ⚠️ | 30 unit + 14 integration tests. Feature tests come with each phase. |

---

## 9. Phase 0 changes (for review)

- `SharedKernel/BaseEntity.cs`: + `CreatedByUserId`, `IsDeleted`.
- `Infrastructure/Persistence/AppDbContext.cs`:
  - Filter is now `TenantId == current && !IsDeleted`.
  - Stamps `CreatedByUserId` on new rows.
  - Turns deletes into soft deletes.
- `SharedKernel/Modules/ComingSoonEndpoints.cs`: the stubs' `/ping`.
- Modules Supermarket, Restaurant, Gym, Waiter, VanSales, Crm: reduced to stubs (entities, configurations, endpoints and the Infrastructure reference removed).
- ModuleRegistry: `ModuleDefinition.IsComingSoon`, catalogue flags, `module.coming_soon` rule, `isComingSoon` in `GET /api/modules`.
- Api:
  - Serilog.
  - `Errors/GlobalExceptionHandler.cs` and `Errors/ProblemDetailsDefaults.cs`; the old `ExceptionHandlingMiddleware` was removed.
  - `Health/HealthResponseWriter.cs` and the database health check.
- Migrations `20261207085139_BaseEntityAuditSoftDeleteAndStubModules` and `HeadOfficeIndexIgnoresDeletedBranches` (the single-head-office index now ignores soft-deleted branches).
- Tests:
  - Rewrote `ArchitectureTests`, `ModuleRulesTests` and `ModuleActivationTests`.
  - New `SoftDeleteAndAuditTests` and `ApiPipelineTests` (WebApplicationFactory).
- Docs: this report, `DECISIONS.md`, updates to `architecture.md` and the README.
