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

Phase 1 resolved the two recorded conflicts on the backend:
- **Create-company form.** `POST /api/companies` now takes one business type plus country, currency, timezone and tax number; only Laundry is accepted. Phase 2 built the onboarding wizard for it.
- **Plans.** The `SubscriptionPlan` enum is gone; plans and subscriptions are entities in the new Subscriptions module (D-011).

---

## 2. Architecture rules (section 3)

| # | Rule | Status | Notes |
|---|---|---|---|
| 3.1 | Modular monolith, one API, one DB; SharedKernel / Infrastructure / Core / Modules / Integrations | ✅ | `backend/src/{PosSaas.SharedKernel, PosSaas.Infrastructure, Core/*, Modules/*, Integrations/*}`, host `PosSaas.Api`. |
| 3.2 | Dependency direction | 🔧 | Already held. Phase 0 added tests for every rule in `ArchitectureTests`: Infrastructure → SharedKernel only; Modules never reference other Modules or Integrations; Integrations never reference Modules; stubs reference SharedKernel only. Core → Core one-way references (Identity, ModuleRegistry → Tenancy) are allowed, see DECISIONS D-003. |
| 3.3 | Shared DB, `BaseEntity.TenantId`, global filters, users not tenant-scoped | 🔧 | `TenantId` filter existed. Phase 0 added `CreatedByUserId`, `IsDeleted`, the combined `TenantId + !IsDeleted` filter and soft delete in `SaveChanges`. `User`, `Company`, `UserCompanyMembership` and `ModuleDefinition` are global (`Entity`). |
| 3.4 | `IModule` + "module active" filter | ✅ | `IModule`, `ModuleInstalledFilter` / `.RequireModule(key)` (Laundry). Stubs expose only an anonymous `/api/{key}/ping`. |
| 3.5 | Transactional outbox | ✅ (skeleton) | `OutboxMessage` + `OutboxProcessor` exist; no dispatchers yet (notifications in Phase 6). |
| 3.6 | Money as `decimal`; prices 2 dp, costs 4 dp; currency per company | ⚠️ | Backend uses `decimal` / `numeric(18,2)`. No cost fields exist yet, `Company.Currency` exists since Phase 1. **Frontend** `shared/utils/money.ts` converts to minor units with JS numbers; replace it with server totals + `Intl` formatting by company currency (Phase 3/5). |
| 3.7 | Server is the source of truth for prices/tax/totals | ❌ | No pricing yet (Phases 3–5). The frontend mock data layer computes nothing money-related. |
| 3.8 | Client-generated UUIDs; idempotent sync | ⚠️ | Ids are `Guid.CreateVersion7()` with `ValueGeneratedNever`, so client ids are accepted. `Sync` module is a ping stub; Dexie `outbox`/`syncEngine` are skeletons (Phase 8). |
| 3.9 | Audit log for sensitive actions | ✅ | `infra.audit_log` records role, staff, branch, module and plan changes and suspensions. No read API yet. `CreatedByUserId` records who created each company-owned row. |
| 3.10 | No business logic in endpoints | ✅ | Endpoints call application services and map `Result` with `ToHttp` / `ToCreated`. |

## 3. Accounts, companies, branches (section 4)

| Spec item | Status | Notes |
|---|---|---|
| 4.1 Sign-up fields (name, email, phone, password, language) | ✅ | `POST /api/auth/signup`. |
| 4.1 First company + **head office auto-created** | ✅ | `POST /api/companies` creates the company, head office `BR1`, five system roles and the Owner membership, enables the business type's app and starts a 14-day trial, in one save. |
| 4.1 **Create-company form** | ✅ | API (business type, country with currency/timezone/tax defaults, tax number; non-Laundry types return `company.business_type_coming_soon`). Phase 2 replaced `CreateCompanyModal` with the onboarding wizard (Laundry only; other types "Coming soon"). |
| 4.2 User | ✅ | FullName, Email or Username, Phone, PasswordHash (optional for PIN-only staff), PreferredLanguage, IsPlatformAdmin, Status. |
| 4.2 Company | ✅ | Country, Currency, Timezone, TaxRegistrationNo, TaxMode, SuspensionReason, CreatedByUserId; BusinessType is Laundry/Supermarket/Restaurant/Gym/VanSales. |
| 4.2 Branch | ✅ | Name, Code (unique per company), Address, Phone, Status, IsHeadOffice; exactly one head office (index + `set-head-office`). |
| 4.2 UserCompanyMembership | ✅ | AllBranches, PIN hash and lockout fields; `user_branch_access` table. |
| 4.2 Role / RolePermission | ✅ | Five system roles per company with default grants (D-013). Companies created before Phase 1 only have Owner. |
| 4.2 CompanyModule | ✅ | CompanyId (TenantId), ModuleKey, Status (NotEnabled/Active/Disabled), EnabledAt. |
| 4.3 Permission strings + permission policies | ✅ | Catalogue per module, `RequirePermission`, branch access via `ITenantContext.CanAccessBranch`, head-office visibility via AllBranches. |
| 4.4 JWT 15 min + rotating refresh 30 days | ✅ | D-010. |
| 4.4 POS PIN login (hashed, lockout after 5) | ✅ | `/api/auth/pin-users`, `/api/auth/pin-login`; 15-minute lockout (D-014). |
| 4.4 select-company with allowed branches | ✅ | Token carries `branch_id`, `all_branches` and allowed branches; middleware re-checks them on each request. |
| 4.5 Platform super-admin | ✅ API / ❌ UI | `/api/admin/*`: companies list/search, detail, suspend/reactivate, plans, assign plan, stats (`ordersToday` is 0 until orders exist). UI in Phase 9. |
| 4.6 **Plans** | ✅ | Plan, PlanPrice, CompanySubscription; branch, user and app limits enforced. Values are placeholders (D-011). No billing or trial-expiry job yet. |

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
| Launcher module cards: Active / Not enabled / Coming soon | ✅ | Phase 2: active apps first, the rest under "More applications" (D-019). |
| Mock data layer | ✅ | Phase 2 replaced it with the API. |
| Old scaffold routes | ✅ | Phase 2 removed `app/modules.ts` and `AdminLayout`; the sidebar comes from active modules and permissions. Restaurant/supermarket pages remain as Coming-soon placeholders. |
| POS touch targets (44 px) and shortcuts | ❌ | Phase 5. |
| Auth screens, onboarding, route guards, toasts, forms (react-hook-form + zod) | ✅ | Phase 2. |

## 8. Non-functional requirements (section 9)

| Spec item | Status | Notes |
|---|---|---|
| Isolation tested | ✅ | `TenantIsolationTests` (EF filter) and HTTP tests: a user of company A cannot select or read company B. |
| Indexes on TenantId + filters | ✅ (partial) | `TenantId` index on every BaseEntity; filter indexes come with each feature. |
| Hashed passwords | ✅ | ASP.NET Core Identity `PasswordHasher<User>`. |
| Rate-limited login, refresh rotation | ✅ | Fixed window per IP (`RateLimiting:Auth`); rotation with reuse detection (D-010). |
| CORS locked to frontend origin | ❌ | No CORS policy yet (dev uses the Vite proxy). The Phase 2 frontend still calls the API through the Vite proxy (same origin); add the policy with deployment. |
| Secrets from configuration / user-secrets | ⚠️ | `appsettings*.json` contain **placeholder** JWT keys and the local docker Postgres password. Move real values to user-secrets or environment variables before any non-local deployment. |
| Soft delete for master data; orders never hard-deleted | 🔧 | Any `Remove()` of a `BaseEntity` becomes `IsDeleted = true`. Cancel/void with reason comes with orders (Phase 5–6). |
| Structured logging (Serilog) | 🔧 | `Serilog.AspNetCore`, configured from the `Serilog` section, with request logging. |
| Health endpoint | 🔧 | `GET /health` (anonymous) → JSON with a `database` check (`AddDbContextCheck<AppDbContext>`). |
| Global exception handler with problem details | 🔧 | `GlobalExceptionHandler` (`IExceptionHandler`) + `UseStatusCodePages`. Every error (500, 400 bad JSON, 401, 403, 404) is `application/problem+json` with `traceId` and `instance`. Exception text only in Development. |
| Tests per module | ⚠️ | 66 unit + 38 integration tests after Phase 1. Feature tests come with each phase. |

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

---

## 10. Phase 1 changes (for review)

- **New Core module `PosSaas.Subscriptions`:** Plan, PlanPrice, CompanySubscription; `GET /api/subscription`, `GET /api/admin/plans`, `PUT /api/admin/companies/{id}/subscription`.
- **Tenancy:**
  - company fields, country and business-type rules, company and branch codes;
  - onboarding, branches CRUD and `set-head-office`;
  - platform admin companies and stats;
  - ports to Identity, ModuleRegistry and Subscriptions (D-009).
- **Identity:**
  - signup, login (email or username), refresh, logout, select-company, me;
  - PIN users, PIN login, set PIN;
  - staff and roles endpoints; refresh tokens; branch access; permission catalogue.
- **ModuleRegistry:**
  - the plan gate now uses the plan's allowed apps (`module.not_in_plan`);
  - `MinimumPlan` is removed;
  - enable/disable is audited.
- **SharedKernel and Infrastructure:**
  - `Result`/`Error` with types, field errors and args;
  - `ResultHttpExtensions`, permission definitions and policies;
  - `IAuditLog` and `infra.audit_log`.
- **Api:**
  - tenant middleware loads branch access;
  - auth rate limiting;
  - en/ar error localization (D-015);
  - development seeder (D-016).
- **Migration `20261207102519_AccountsBranchesRolesPlansAndAuditLog`.** EF's guessed renames were corrected by hand: `IsActive` → `IsPlatformAdmin` and `Plan` → `TaxMode` are not renames. Existing rows are backfilled:
  - user status and language;
  - Owner system role and AllBranches;
  - company country, currency, timezone and tax mode;
  - business-type mapping;
  - branch codes and status;
  - a Trial subscription per company.
- **Tests:**
  - unit tests for codes, countries, business types, PIN policy, staff rules and the permission catalogue;
  - HTTP integration tests (shared `ApiFixture`) for onboarding, refresh rotation and reuse, tenant isolation, plan limits, permissions, branch access, deactivation, PIN lockout, platform admin, audit entries, rate limiting, localized errors and the demo seed.

## 11. Phase 2 changes (for review)

- **Auth screens:**
  - sign up, log in (email or username), and forgot password (stub, D-020);
  - token refresh in the API client and logout (D-017).
  - A signed-in user who opens `/login` goes to the launcher. A sign-up continues to onboarding.
- **Onboarding wizard:**
  - Steps: company details → country, currency, timezone and tax → done.
  - Only Laundry can be picked; the other business types show "Coming soon".
  - Picking a country fills in its currency and timezone.
- **Launcher:**
  - Company selector, create company (goes to onboarding), and a summary row: business type, plan and trial days left, role, active apps.
  - App cards marked Active, Not enabled or Coming soon (D-019).
- **App shell:**
  - Top bar with company and branch switchers (D-018), notifications bell (0, D-020), EN/AR switch and user menu.
  - Sidebar built from active modules and permissions, with "Switch user" to the PIN screen.
- **Settings:**
  - Company profile (read-only).
  - Branches: add, edit, delete, set head office, plan limit.
  - Staff & access: add by email or username, edit role and branches, set PIN, deactivate and reactivate.
  - Roles & permissions, Applications (enable/disable), and Subscription (read-only, with usage bars).
  - Every tab is behind its permission.
- **POS PIN switch:**
  - user tiles, a keypad and keyboard entry;
  - wrong-PIN and lockout messages;
  - opens the first active app.
- **Route guards:** signed in, company selected, module active (with a separate "coming soon" message), permission present; plus a 404 page.
- **Shared frontend pieces:**
  - form fields wired to react-hook-form + zod, with server field errors and conflict codes shown on their fields;
  - toasts, confirm dialog, skeletons and empty states;
  - Intl date formatting in the company timezone.
- **i18n:** new `common`, `auth`, `onboarding` and `settings` namespaces in en and ar, including Arabic plural forms.
- **Removed:** the mock data layer, `CreateCompanyModal`, `app/auth.ts`, `app/modules.ts` and `AdminLayout`.
- **Backend:** `POST /api/auth/forgot-password` (stub) with an integration test.
- **Verified:** a headless-browser walk through sign-up → onboarding → launcher → settings (branch, staff with PIN, role permissions) → Arabic RTL → PIN switch → sign-out → seeded owner login.
- **Not done in Phase 2:**
  - no reset email;
  - no notifications API;
  - profile editing is Phase 3;
  - no frontend unit-test runner (the checks were the type-checked build, oxlint and the browser walk);
  - platform-admin UI is Phase 9.

## 12. v2 rework of Phases 0–2 (for review)

Spec v2 (`docs/PRODUCT_SPEC.md`) and the Figma screens changed the sign-up flow and the application catalogue. Phases 0–2 were reworked to match.

- **Modules:**
  - Supermarket was renamed to **Inventory & Accounts** (`PosSaas.Modules.InventoryAccounts`, key `inventory-accounts`). It is always on: staged for every new company, cannot be disabled and skips the plan gate (D-022).
  - **Retail POS** (`retail-pos`) is a new coming-soon stub.
  - Laundry, Retail POS, Restaurant, Gym and Van Sales require Inventory & Accounts.
  - The Inventory & Accounts permissions (inventory/accounts groups) are registered with their default role grants.
- **Companies:**
  - `BusinessType` was removed; a company now has an optional `Industry` (fixed list, `GET /api/companies/industries`) and `Address`.
  - `GET /api/companies/countries` adds the dial code, phone digit counts and the tax-number label (GSTIN or TRN). Qatar and Kuwait have no VAT yet (D-026).
  - `POST /api/companies` returns `{ company, session }`, and the new company is selected at once.
- **Sign-up (spec 4.1, Figma "Complete Your Account"):**
  - Fields: business name, email, phone with country code (per-country digit rules), WhatsApp (or "same as phone"), password and confirmation, and an optional referral code.
  - The password policy requires 8+ characters with an uppercase letter, a lowercase letter, a digit and a special character, on both server and client. It also applies to staff passwords.
  - The "Setting up" and "Account Created" dialogs and the Figma button states are in place.
  - Sign-up creates the account only, with no company (D-021, D-025).
- **Sessions:**
  - The refresh token moved to an httpOnly cookie, and "Remember me" was added to sign-in (D-017 update).
  - `user.signed_up` and `company.created` are audited.
- **Launcher (Figma):**
  - "Welcome, {business name}".
  - Before the first company exists, the company card shows a "Create your first company" empty state, and the app cards appear disabled (`GET /api/modules/catalogue`).
  - All apps are in one grid with Active · Included / Active / Set up (with confirmation) / Coming soon states. This supersedes D-019 (D-024).
  - Companies are created in a modal. The `/onboarding` wizard was removed.
- **Settings:**
  - Company profile shows industry, tax number and address.
  - Applications shows Inventory & Accounts as "Included with every company".
  - Roles has labels for the inventory and accounts permission groups.
- **Seed:** "Fresh Mart Trading" (UAE; head office and Al Barsha), with `owner@freshmart.demo`, `manager@freshmart.demo`, `rahul.cashier` and `sara.staff` (see README).
- **Migration:** `SignupV2CompanyIndustryAndInventoryAccounts`. It moves BusinessType into Industry, adds the user's v2 fields and `RefreshToken.Persistent`, and activates Inventory & Accounts for existing companies. Its Down reverses these changes.
- **Verified:**
  - `dotnet build`; `dotnet test` (96 unit, 56 integration); `npm run build`; oxlint.
  - A headless-Edge walk on the real API covered: sign-up validation → Setting up → Account Created → empty launcher → create company (UAE fills AED/Asia/Dubai, TRN label) → set up Laundry → sign out → wrong password → sign in with the cookie (httpOnly, `/api/auth`, Strict; no refresh token in localStorage) → Arabic RTL at 375px. No console errors.
- **Not done / open:**
  - Email verification (feature flag off) and the referral programme: "Apply" only checks the format.
  - Profile editing comes in Phase 3.
  - Inventory & Accounts screens are a placeholder until Phases 3–5.
  - The phone rules exist in two copies, server and client (D-023).

## 13. Phase 3 changes (for review)

- **Tax engine** (`PosSaas.Tax`, D-027):
  - India GST: CGST + SGST within a state, IGST between states. The place of supply comes from the company's GST state and the customer's state or GSTIN.
  - GCC VAT, and no tax.
  - Inclusive or exclusive prices, line and bill discounts (amount or %), line-level rounding, a per-rate summary.
  - The GST slabs, GCC VAT rates, Indian GST state codes and GSTIN/TRN format checks.
  - `POST /api/tax/calculate` applies the company's rules.
- **Company settings** (D-028):
  - Editable business profile (phone, email, GSTIN/TRN; in India the GST state comes from the GSTIN), currency, timezone, language and industry.
  - Logo upload (D-032).
  - Tax settings: registered or not, inclusive or exclusive prices, default rate.
  - Receipt settings: header, footer, logo, tax breakdown, English + Arabic.
  - Financial-year start.
- **Document numbering** (D-029): per branch, document type and financial year, with prefix, digits and optional parts. It is safe when numbers are taken at the same moment. Types are registered by modules (`sales.invoice`, `sales.credit_note`, `sales.payment_receipt`, `laundry.order`).
- **Payment methods** (spec 5.5): created with every company (Cash, Card, UPI in India, Bank transfer, Credit). Companies can rename, reorder, switch off or add methods. Cash and Credit cannot be deleted, and at least one method stays active.
- **Max discount per role** (D-033), editable on the Roles page.
- **Customers** (spec 5.4, D-030, D-031):
  - Name, phone (unique per company), alternate phone, email, GSTIN/TRN, GST state, preferred language, tags, notes and up to five addresses.
  - Search by phone or name, filter by tag, and a phone lookup for the POS.
  - Balance and credit limit, with the limit behind `customers.credit_limit`. The `ICustomerLedger` port is ready for Phase 5.
- **Frontend:**
  - New settings tabs: Business profile (editable, with logo), Tax (with a worked example calculated by the server), Receipts (live 80 mm preview, bilingual), Numbering, Payment methods. The Roles page gains a max-discount field.
  - Customers: list with search as you type, tag chips and paging. Phones get a card list. When a number is not found, the page offers to add a customer with it.
  - Customer detail page: contact and tax, addresses, credit, and an order history placeholder.
  - Add/edit customer dialog with addresses and tags.
  - Every string is in en and ar.
- **Migration** `Phase3SettingsTaxNumberingCustomers`, which also backfills existing companies:
  - GST state from the GSTIN, settings and payment methods;
  - role discount limits and the new Manager permission;
  - normalized customer phones.
- **Verified:**
  - `dotnet build`, `dotnet test` (161 unit, 76 integration), `npm run build`, oxlint.
  - A headless-Edge walk on the seeded UAE company covered: profile save and logo upload → tax switched to exclusive → receipt header, footer and bilingual preview → invoice prefix → a new payment method → cashier discount → add a customer from an unknown number (TRN validation, tag, address) → credit limit → search by part of the phone and by name → Arabic RTL and 375 px. No console errors and no horizontal overflow.
- **Not done / open:**
  - Cash rounding (1 / 0.25), and enforcing discount limits on sales (needs the POS).
  - Temporary offline numbers.
  - Customer order history and ledger postings (Phase 5).
  - CRM sync through the outbox.
  - Working hours and laundry due-date defaults (spec 5.1), which arrive with Laundry.
  - Receipt printing and PDF invoices (later phases). The receipt preview here is for settings only.

## 14. Phase 4 changes (for review)

- **Items** (spec 5.12; Figma "Product Master"):
  - What an item has:
    - names in English and Arabic, and a code (`PRD-000001`, or the company's own);
    - barcodes, which can belong to a unit;
    - a category and brand, with their lists managed in a dialog;
    - a type: Stock, Service or Non-stock;
    - a base unit, plus up to five alternate units with factors and prices;
    - purchase and selling prices, a tax rate (the company's allowed rates), HSN/SAC, reorder level, image, location and active flag.
  - The item list has KPI cards (total, low stock, out of stock, value), search, filters and paging.
  - Opening stock can be entered when creating an item.
- **Stock:**
  - Append-only ledger plus a snapshot per branch, with the weighted average and locking (D-034).
  - Negative stock is allowed and flagged.
  - Transfers between branches move stock at cost.
  - Adjustments take a reason (damage, expiry, count correction, theft, samples, other).
  - Opening stock can be imported from CSV (code, quantity, cost).
- **Suppliers:** code, contact, GSTIN/TRN (with the GST state taken from it), payment terms, opening balance and running balance (D-039).
- **Purchases** (Figma purchase invoice and its dialogs):
  - Purchase orders: draft → open → closed or cancelled.
  - Purchase invoices:
    - Lines are added by search or barcode scan; a second scan of the same product adds one to its line.
    - Each line has quantity, free quantity, rate, discount (% or amount) and tax rate.
    - Rates can be tax-inclusive or exclusive; totals are estimated as you type and recalculated by the server.
    - Open purchase-order quantities can be imported; documents can be attached (PDF, images, xlsx, csv).
    - Posting has the "Unable to Post", review-and-confirm, duplicate and "Posted" dialogs.
  - Purchase returns go out at average cost and cannot exceed what the linked invoice received.
- **Events:** every posting writes an event to the outbox for Accounts (D-037).
- **Reports:** stock on hand, valuation by category, stock movement, low stock / reorder and the purchase register, with filters, CSV and print/PDF (D-040).
- **Permissions:** new `inventory.purchases.post` and `inventory.reports.view`, granted to Manager. The migration grants them to existing Manager roles.
- **Frontend:** the Inventory & Accounts app has its own sidebar sections (Items, Suppliers, Purchases, Stock, Reports), and every string is in en and ar.
- **Migration:** `Phase4InventoryItemsPurchasesStock` adds 19 tables in the `inventory` schema.
- **Bugs found and fixed while building:**
  - a cross-company leak in reports from `IgnoreQueryFilters` in a join (D-041);
  - date filters failing on UTC timestamps.
  Both have tests.
- **Verified:**
  - `dotnet build`; `dotnet test`: 167 unit tests, 88 integration tests.
  - The integration tests cover:
    - the weighted average after several purchases;
    - sales leaving at the average;
    - transfers keeping the total value;
    - the negative-stock warning;
    - idempotent posting under four racing requests;
    - duplicates, purchase-order receiving and closing, return limits;
    - reports and CSV, permissions and company isolation.
  - `npm run build` and oxlint pass.
  - A headless-Edge walk on the seeded UAE company covered: item with a carton unit and opening stock → supplier → purchase invoice by double scan plus the picker, with free quantity → review and post → duplicate warning and "post anyway" → "Unable to post" → transfer to Al Barsha → adjustment below zero → movement and register reports → Arabic RTL and 375 px. No console errors.
- **Not done / open:**
  - Batches, expiry and FIFO (D-036).
  - Cancelling posted documents, supplier payments and journal entries (Phase 5).
  - Hiding purchase costs from roles without a cost permission (Figma "Permission Preview").
  - Server-side PDF.
  - Bulk item import (only opening stock is importable).
  - Lazy-loading translation namespaces: the main bundle is now about 540 kB unzipped.

## Phase 4B — Sales invoices (10 Dec 2026)
- **Added on request** between Inventory (Phase 4) and Accounts (Phase 5); the prompt is in docs/BUILD_PROMPTS.md (D-042).
- **Backend:**
  - Schema `sales`: `sales_invoices`, `sales_invoice_lines`, `sales_invoice_payments` (migration `Phase4bSalesInvoices`, which also grants the new permissions to existing Manager and Cashier roles).
  - `/api/inventory/sales-invoices`: list (search, status, paged), get, create, update and delete drafts, and `{id}/post` with payments.
  - Walk-in or saved customer (GSTIN/state decide CGST+SGST or IGST); selling prices; line and bill discounts within the role's limit (D-044); tax-inclusive or exclusive.
  - Posting: payments (split, no Credit method, not more than the total), the rest on the customer's account within the credit limit, walk-in pays in full (D-043); stock out at average cost with the cost kept per line; `SalesInvoicePosted` to the outbox; audit entry.
  - Sales register report (`reports/sales-register`, CSV too).
  - Line responses carry the item's base unit, so reopened drafts keep their unit choices.
- **Frontend:** a Sales section in Inventory & Accounts:
  - invoice list;
  - invoice editor reusing the purchase line grid at selling prices, with the stock available per line;
  - customer picker with walk-in;
  - bill discount and live totals;
  - payment dialog with split methods, reference, change and the rest on account;
  - "Posted" dialog;
  - printable A4 tax invoice with the per-rate tax summary (CGST/SGST, IGST or VAT);
  - sales register on the reports page.
  - All strings are in en and ar.
- **Fixed on the way (from Phase 4):**
  - The "Unable to post" list never matched line errors (a regex had lost its escapes).
  - On phones, tables' hidden "Actions" labels escaped their scroll boxes and widened the whole page (items 733 px, invoices 918 px on a 375 px screen). Table scroll wrappers are now positioned.
- **Verified:**
  - `dotnet build`; `dotnet test`: 167 unit and 95 integration tests. The 7 new tests cover totals and selling prices, walk-in rules, the discount limit, overpayment, the credit limit and balance, stock at average cost and idempotent posting.
  - `npm run build` and oxlint pass.
  - Headless-Edge walk on the seeded UAE company: walk-in invoice with a 5% bill discount (estimate matched the server, AED 19.45) → cash over-tendered with change → posted → A4 print; a walk-in short payment is blocked; saved customer with cash + bank transfer split and the rest on account; list, sales register with totals, Arabic RTL and 375 px. No console errors.
- **Not done / open:**
  - Cancelling posted invoices, credit notes and sales returns; customer receipts (Phase 5).
  - A manager override for discounts above the limit.
  - Server-side PDF and emailing the invoice.
  - Quotations and sales orders.

## Phase 5 (in progress): ERP screens merge, sign-in and masters (12 Dec 2026)
- **Merge (D-046):**
  - The designer's ERP screens (`feature/businesshub-inventory-settings`) are merged onto Phases 1–4B on branch `phase-5-erp-merge`. The frontend is the designer's branch.
  - Backend: both lines kept. The feature branch's duplicate `/api/branches` is removed, and its Phase-0 migrations are replaced by `Phase5MergeAccountingTaxesVoucherSeries` plus a backfill of financial years and voucher series for existing companies.
- **Sign-in:**
  - The Figma login, sign-up and forgot-password screens (the designer's branch had none), with session, token refresh and route guards.
  - Launcher on `/companies/mine` and `/modules`, switching the session per company.
  - Company creation from the designer's page continues in the new company.
- **Masters:**
  - Company, branch, supplier, category (now with a parent and status) and stock location (new) lists, with an add/edit dialog in the page's style.
  - Customer Master (code, Arabic name, WhatsApp, type, payment terms, opening balance, loyalty points, status, summary cards, CSV import/export).
  - Product Master on the inventory items API (cards, opening stock, brand typed or picked, image, CSV import/export).
- **Shell:** the sidebar and universal search are in English and Arabic. The search screen list reloads after sign-in and company switch; product search uses inventory items.
- **Fixed on the way:**
  - Voucher-series list query (failed with an in-memory join); its raw locking queries.
  - Voucher series and financial years were scoped by the session's working branch, so owners could not manage financial years.
  - Codes without the financial year (customer, supplier and product codes) used a per-year counter and would repeat after year end.
- **Verified:**
  - `dotnet build`; `dotnet test`: 195 unit and 111 integration tests.
  - `npm run build` and oxlint (no new warnings).
  - Headless-Edge walks: sign-in, launcher, create company, each master (add/edit, import, Arabic).
- **Not done / open:**
  - Sales, purchases, stock and accounting screens of the designer's branch are still browser-only or empty: next steps.
  - Customer profile images.
  - Stock per location (D-046).
  - Spreadsheet (.xlsx) import (CSV only).
