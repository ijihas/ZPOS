# Architecture decisions

A running log of architecture decisions, newest last. Add an entry whenever a phase makes a choice that
the spec does not settle, or deliberately deviates from it. Keep entries short:

```
## D-NNN: Title
- Date / phase:
- Context: why a decision was needed
- Decision: what we chose
- Consequences: what follows, what to watch
```

Entries D-001 to D-004 record choices that were already in the skeleton before Phase 0, so they are written down in one place.

---

## D-001: Modular monolith with one EF Core context
- **Date / phase:** before Phase 0 (scaffold), confirmed in Phase 0.
- **Context:** spec 3.1 asks for one API and one database, with code split by module.
- **Decision:**
  - There is a single `AppDbContext` in Infrastructure. Each module owns its entity configurations and registers its assembly with `services.AddEntityConfigurationsFrom(assembly)`.
  - Each module maps its tables to its own PostgreSQL schema (`tenancy`, `identity`, `module_registry`, `laundry`, …).
  - All migrations live in `PosSaas.Infrastructure/Persistence/Migrations`.
- **Consequences:** a single migration history and transactions that can span modules (needed by the outbox). The schemas mark which module owns which tables. A module must not query another module's tables directly; it goes through an interface defined in Core.

## D-002: Company = tenant; `TenantId` column holds the CompanyId
- **Date / phase:** before Phase 0.
- **Context:** spec 3.3 asks for shared-database multi-tenancy with `BaseEntity.TenantId` (= CompanyId).
- **Decision:**
  - Company-owned rows inherit `BaseEntity`.
  - Global rows (User, Company, UserCompanyMembership, ModuleDefinition) inherit `Entity` and are not filtered.
  - The company comes from the `company_id` claim issued by `POST /api/auth/select-company`.
  - `TenantResolutionMiddleware` returns 403 unless the user is an active member of an active company.
- **Consequences:** queries are isolated automatically. Cross-company reads (platform admin, `/companies/mine`) must use global entities or explicitly call `IgnoreQueryFilters()`, and need a test.

## D-003: Core modules may reference other Core modules one way
- **Date / phase:** before Phase 0; recorded in Phase 0.
- **Context:** spec 3.2 forbids Core → Modules/Integrations. It does not settle Core → Core.
- **Decision:**
  - One-way Core → Core references are allowed. Identity and ModuleRegistry reference Tenancy.
  - Tenancy defines the ports it needs (`ICompanyMembershipDirectory`, `ICompanyAppStats`), and the other Core modules implement them. This avoids cycles.
- **Consequences:** a new Core → Core reference must not create a cycle; add it to this entry when you add one. Architecture tests guard the spec rules; cycles are prevented by the compiler.

## D-004: Ids are UUID v7 generated in code
- **Date / phase:** before Phase 0.
- **Context:** spec 3.8 asks for client-generated UUIDs for offline records.
- **Decision:** `Entity.Id = Guid.CreateVersion7()` and EF uses `ValueGeneratedNever()`. The server accepts ids that come from clients.
- **Consequences:** ids are time-ordered, which keeps B-tree indexes efficient. Sync handlers (Phase 8) must treat a repeated id as "already applied" so pushes are idempotent.

## D-005: `BaseEntity` audit fields and soft delete in `SaveChanges`
- **Date / phase:** 7 Dec 2026, Phase 0.
- **Context:** the Phase 0 brief requires `BaseEntity` to carry `CreatedByUserId` and `IsDeleted`, with the global filter handling both. Spec 9 says master data is soft-deleted and orders and payments are never hard-deleted.
- **Decision:**
  - `CreatedByUserId` (nullable) is set from `ITenantContext.UserId` when a row is added. It stays null for system work such as seeding and background jobs.
  - Every `Remove()` of a `BaseEntity` becomes `IsDeleted = true` plus `UpdatedAt`. There is no hard-delete path through EF.
  - The global filter is `TenantId == current && !IsDeleted`.
  - Unique indexes that must ignore deleted rows filter on `NOT "IsDeleted"`, as the single-head-office index does.
- **Consequences:**
  - "Deleted" rows still count against unique indexes unless those indexes filter them out. Check this for each new unique index.
  - Business documents (orders, payments) must still use explicit **cancel/void with a reason**, not `Remove()`. Soft delete is only a safety net for them.
  - Real purges (for example GDPR requests) will need raw SQL or a dedicated tool; that is a later decision.
  - `Entity` (global rows) has no soft delete. Users and companies use a `Status` field instead.

## D-006: Non-MVP applications are "Coming soon" stub modules
- **Date / phase:** 7 Dec 2026, Phase 0.
- **Context:** Laundry is the only MVP module (spec 1, 7). The skeleton had full projects for six other apps, with placeholder tables, and they could be enabled.
- **Decision:**
  - Supermarket, Restaurant, Gym, Waiter, VanSales and Crm stay as **registered** `IModule` projects with only `Permissions.cs` and an anonymous `GET /api/{key}/ping` that returns `{ module, availability: "ComingSoon" }`. They have no entities and reference SharedKernel only.
  - `ModuleDefinition.IsComingSoon` is part of the seeded catalogue. `ModuleRules.CanEnable` rejects these modules with `module.coming_soon` (HTTP 409).
  - The placeholder tables were dropped by migration `BaseEntityAuditSoftDeleteAndStubModules`.
- **Consequences:**
  - To build one of these modules later: clear `IsComingSoon` (a new migration), add its Domain/Infrastructure/Endpoints, and replace the ping with a route group guarded by `.RequireModule(key)`.
  - Dependency rules (Waiter requires Restaurant) are kept in the catalogue and tested on synthetic definitions.
  - The empty PostgreSQL schemas of the dropped tables (`gym`, `restaurant`, …) remain; they are harmless.

## D-007: Errors are RFC 9457 problem details; logging with Serilog; `/health` checks the database
- **Date / phase:** 7 Dec 2026, Phase 0.
- **Context:** spec 9 asks for structured logging (Serilog), a health endpoint and a global exception handler with problem details.
- **Decision:**
  - **Exception handling:**
    - `GlobalExceptionHandler` (`IExceptionHandler`) with `UseExceptionHandler()` replaces the custom middleware.
    - `UseStatusCodePages()` turns empty 401, 403 and 404 responses into problem details.
    - Every problem response gets `traceId` and `instance`.
    - Exception messages appear in the response only in Development.
    - Expected business failures are not exceptions. Handlers return `Result`, and endpoints map them to `TypedResults.Problem` with a machine-readable `code` extension (for example `module.coming_soon`), which the frontend translates.
  - **Logging:** Serilog is configured from the `Serilog` configuration section (console sink for now) and logs every request.
  - **Health:** `GET /health` is anonymous and returns JSON with a `database` check, tagged `ready`.
- **Consequences:**
  - New endpoints must not catch-and-swallow exceptions, and should return `code` values the UI can translate.
  - Sinks for production (file or Seq) are chosen together with hosting (spec 7).

## D-008: Plans stay as an enum until Phase 1
- **Date / phase:** 7 Dec 2026, Phase 0.
- **Context:** spec 4.6 requires a `Plan` entity with limits and a `CompanySubscription` with a 14-day trial. The skeleton has `SubscriptionPlan { Free, Basic, Pro, Enterprise }` on `Company`, used by `ModuleDefinition.MinimumPlan`.
- **Decision:** Phase 0 only records the conflict (`GAP_REPORT.md`). Phase 1 replaces the enum: it removes `Company.Plan`, `ModuleDefinition.MinimumPlan` and the enum, replaces the plan gate in `ModuleRules` with the plan's `AllowedModuleKeys`, and adds subscriptions.
- **Consequences:** until Phase 1, module plan checks use placeholder values (every app has `MinimumPlan = Free`).
