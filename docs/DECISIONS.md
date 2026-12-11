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

## D-008: Plans stay as an enum until Phase 1 (superseded by D-011)
- **Date / phase:** 7 Dec 2026, Phase 0.
- **Context:** spec 4.6 requires a `Plan` entity with limits and a `CompanySubscription` with a 14-day trial. The skeleton has `SubscriptionPlan { Free, Basic, Pro, Enterprise }` on `Company`, used by `ModuleDefinition.MinimumPlan`.
- **Decision:** Phase 0 only records the conflict (`GAP_REPORT.md`). Phase 1 replaces the enum: it removes `Company.Plan`, `ModuleDefinition.MinimumPlan` and the enum, replaces the plan gate in `ModuleRules` with the plan's `AllowedModuleKeys`, and adds subscriptions.
- **Consequences:** until Phase 1, module plan checks use placeholder values (every app has `MinimumPlan = Free`).

## D-009: Cross-module ports live in Tenancy; plans get their own `Subscriptions` module
- **Date / phase:** 7 Dec 2026, Phase 1.
- **Context:** onboarding (Tenancy) must create roles and the Owner membership (Identity), enable an app (ModuleRegistry) and start a trial (plans). D-003 lets Core modules reference each other one way only, and Identity, ModuleRegistry and the plans already depend on Tenancy.
- **Decision:**
  - Tenancy owns small port interfaces:
    - `ICompanyMembershipDirectory` (implemented by Identity);
    - `ICompanyAppStats` and `ICompanyModuleActivator` (ModuleRegistry);
    - `ICompanySubscriptions` (Subscriptions).
  - Each port has a `Stage…` method that adds rows to the shared `AppDbContext` without saving. `OnboardingService` saves once, so a company is created whole or not at all.
  - Plans and subscriptions are a new Core project, `PosSaas.Subscriptions` (schema `subscriptions`), registered after ModuleRegistry.
- **Consequences:** Tenancy never references Identity, ModuleRegistry or Subscriptions. A new cross-module need gets a port in the lower module, not a new reference.

## D-010: Session tokens: 15-minute JWT, rotating 30-day refresh token with reuse detection
- **Date / phase:** 7 Dec 2026, Phase 1.
- **Context:** spec 9 asks for short-lived access tokens, refresh rotation and rate-limited login.
- **Decision:**
  - The access token is a JWT that lasts 15 minutes. It carries `company_id`, `branch_id`, `all_branches`, `allowed_branch`, `permission` and `platform_admin` claims.
  - The refresh token is an opaque random value; only its SHA-256 hash is stored, in `identity.refresh_tokens`. Each refresh revokes the old token and issues a new one in the same `FamilyId`.
  - Presenting an already-rotated token revokes the whole family and returns `auth.refresh_reused`.
  - A user token (after signup or login) has no company. `POST /api/auth/select-company` exchanges it for a company token.
  - The tenant middleware re-reads membership, company status and branch access on every request. Deactivating staff or suspending a company therefore takes effect at once, without waiting for the token to expire.
  - Signup, login, refresh and PIN login share a fixed-window rate limit per IP: `RateLimiting:Auth`, 10 requests per 60 s by default, answered with 429 `rate_limit.exceeded`.
- **Consequences:**
  - The frontend (Phase 2) must refresh before expiry and drop the session on `auth.refresh_reused`.
  - Behind a reverse proxy, forwarded headers must be configured, or every client shares one IP partition.

## D-011: Plan limits and prices are placeholders
- **Date / phase:** 7 Dec 2026, Phase 1.
- **Context:** spec 4.6 names the plan fields but not the values.
- **Decision:** the plans are seeded with fixed ids in `PlanCatalogue` (`HasData`):

  | Plan | Max branches | Max users | Apps | Monthly price |
  |---|---|---|---|---|
  | Trial | 2 | 5 | laundry | — |
  | Starter | 1 | 5 | laundry | INR 999, AED/SAR/QAR 59, OMR 6, KWD 5, BHD 6 |
  | Professional | 5 | 25 | all | INR 2499, AED/SAR/QAR 149, OMR 15, KWD 12, BHD 15 |

  - A trial lasts 14 days.
  - The user limit counts active memberships, including the Owner.
  - A company without a subscription has no limits; this applies only to rows created before Phase 1, and the migration gives every existing company a Trial.
- **Consequences:** real prices need a new migration (or a later admin editor); never edit the applied one. Billing and trial expiry handling are not built yet.

## D-012: Kuwait and Qatar default to no tax
- **Date / phase:** 7 Dec 2026, Phase 1.
- **Context:** spec 4.1 lists GCC countries but not each one's tax status. Kuwait and Qatar have not introduced VAT.
- **Decision:**
  - India defaults to `IndiaGST`.
  - UAE, Saudi Arabia, Oman and Bahrain default to `GCCVAT`.
  - Kuwait and Qatar default to `None`.
  - Currency and timezone also come from the country and can be overridden on the request.
- **Consequences:** tax settings (Phase 3) must let a company change `TaxMode`.

## D-013: Permission catalogue and default role grants
- **Date / phase:** 7 Dec 2026, Phase 1.
- **Context:** spec 4.3 defines system roles and permission strings, and says the Owner always has everything.
- **Decision:**
  - Each module declares `PermissionDefinition(key, group, defaultRoles, ownerOnly)` through `services.AddPermissions(...)`. `PermissionCatalog` collects them.
  - Onboarding creates the five system roles (Owner, Manager, Cashier, Waiter, Staff) with the default grants.
  - The Owner holds the wildcard `*`, and its role cannot be edited. Owner-only permissions (`billing.manage`, `company.delete`) cannot be given to other roles.
  - Endpoints use `.RequirePermission(key)`, which maps to the policy `permission:<key>`.
  - Branch access:
    - `AllBranches` (head-office visibility) on the membership, or rows in `user_branch_access`;
    - `ITenantContext.CanAccessBranch` is the helper for later phases.
  - A manager without all-branch access can only grant branches they have.
- **Consequences:** new features add their permission keys in their own module. Custom (non-system) roles are not created yet.

## D-014: Staff can sign in with a username, and POS PINs lock after 5 failures
- **Date / phase:** 7 Dec 2026, Phase 1.
- **Context:** spec 4.3 and 4.4 say staff may have no email and switch users on a shared POS with a PIN.
- **Decision:**
  - A user has an email or a username (database check constraint).
  - Staff created with a username may have a password, a PIN, or both.
  - The PIN is exactly 4 digits, hashed with the Identity password hasher, and stored per membership.
  - Five wrong PINs lock it for 15 minutes; an Owner or Manager resetting the PIN clears the lock.
  - `POST /api/auth/pin-login` needs a company token already on the device and keeps the device's branch.
- **Consequences:** no invite email is sent. An existing user added by email simply gains the membership. Email invites need the mail service (later phase).

## D-015: Error messages are localized on the server from the error code
- **Date / phase:** 7 Dec 2026, Phase 1.
- **Context:** all UI text must be en/ar. Problem titles were English strings.
- **Decision:**
  - The API selects en or ar from `Accept-Language` and translates the problem `title` from `Localization/errors.{en,ar}.json` by error `code`, filling `{placeholders}` from `args`.
  - Validation messages are translated too; the raw field codes stay in `fieldCodes` so the frontend can render its own text if it prefers.
- **Consequences:** every new error code needs an entry in both files. A missing entry falls back to English and then to the code itself.

## D-016: Development seed data comes from configuration
- **Date / phase:** 7 Dec 2026, Phase 1.
- **Context:** the platform admin must not be hard-coded, and demo data must never reach production.
- **Decision:**
  - `DevDataSeeder` runs at startup only when `Seed:Enabled` is set; only `appsettings.Development.json` sets it.
  - It creates the platform admin from `Seed:PlatformAdmin`.
  - With `Seed:DemoData` it also creates "Fresh Clean Laundry": India, two branches, a manager, a cashier and a staff member.
  - The seeder is idempotent.
- **Consequences:** the development passwords in `appsettings.Development.json` are placeholders for local use only. In other environments, set the admin through user-secrets or environment variables.

## D-017: The frontend session lives in localStorage and is refreshed by the API client
- **Date / phase:** 7 Dec 2026, Phase 2.
- **Context:** the API issues a 15-minute access token and a rotating refresh token (D-010). The UI must survive reloads and keep tabs in step.
- **Decision:**
  - The whole `AuthTokensResponse` is the session, stored under `possaas.session` and read through `useSyncExternalStore`; other tabs follow through the `storage` event.
  - The API client refreshes when the access token has under 30 seconds left, and once more after a 401. Refreshes are single-flight, so parallel requests share one rotation (a second rotation would trip reuse detection).
  - A failed refresh clears the session, and the route guards send the user to `/login`.
- **Consequences:** a script that runs on the page could read the tokens. This is acceptable for now. Moving the refresh token to an httpOnly cookie is a later hardening step that needs an API change.
- **Update (8 Dec 2026, v2 rework):** the refresh token has moved to an httpOnly cookie, so page scripts can no longer read it.
  - The cookie is `possaas_rt` with `Path=/api/auth`, `SameSite=Strict` and `Secure`.
  - "Remember me" makes it persistent; without it, it is a browser-session cookie. That choice is stored per token (`RefreshToken.Persistent`) and carried over on rotation, select-company and PIN login.
  - The JSON body no longer contains the refresh token. `refresh` and `logout` read the cookie, and `logout` clears it.
  - The stored session holds only the access token and scope.
  - Refreshes are serialized across tabs with `navigator.locks`. Before refreshing, the client re-reads localStorage, because another tab may already have rotated the cookie.
  - Only the access token (15 minutes) is still readable by scripts.

## D-018: Switching company or branch clears the query cache
- **Date / phase:** 7 Dec 2026, Phase 2.
- **Context:** company and branch are part of the token, not of each URL, so cached data from the previous scope would be wrong.
- **Decision:** a switch calls `POST /api/auth/select-company`, then clears the TanStack Query cache and stores the new session. Login, sign-up, PIN login and logout clear the cache too.
- **Consequences:** every switch refetches. Query keys don't need a company id.

## D-019: The launcher lists active apps first, then "More applications" (superseded by D-024)
- **Date / phase:** 7 Dec 2026, Phase 2.
- **Context:** the spec asks for module cards marked Active, Not enabled or Coming soon. Earlier feedback asked that apps that aren't enabled not crowd the launcher.
- **Decision:** the main grid shows only Active apps. Every other app appears below in a separate "More applications" section, either Not enabled (with an Enable button for users with `modules.manage`) or Coming soon. Opening a Coming-soon app's URL shows "coming soon", not "not enabled".
- **Consequences:** if the second section is unwanted, it is one component (`ApplicationsGrid`) to remove.

## D-020: Phase 2 stubs
- **Date / phase:** 7 Dec 2026, Phase 2.
- **Decision:**
  - `POST /api/auth/forgot-password` validates the email and always returns 202 without revealing whether the account exists. No email is sent until a mail service exists.
  - The notifications bell shows 0 until the notifications feature exists.
  - The company profile is read-only. Editing it comes with company settings in Phase 3.
  - "Profile" in the user menu opens Settings for now.
- **Consequences:** each stub is marked with a TODO in code and listed in the Phase 2 section of `GAP_REPORT.md`.

## D-021: Username stays globally unique; FullName is the display name
- **Date / phase:** 8 Dec 2026, v2 rework.
- **Context:**
  - v2 sign-up asks for a business name, not a person's name.
  - Staff can sign in with a username (D-014), and a username sign-in has no company to scope it.
- **Decision:**
  - `User.BusinessName` holds what was typed at sign-up. `User.FullName` stays the display name, set to the business name for owners who sign up and to the person's name for staff.
  - The launcher greets with `businessName ?? fullName`.
  - Usernames stay unique across the whole platform, because they are login names.
- **Consequences:** two companies cannot both have a staff user "rahul.cashier". The UI shows the server's "username taken" on the field.

## D-022: Inventory & Accounts is always on
- **Date / phase:** 8 Dec 2026, v2 rework.
- **Context:** spec v2 makes Inventory & Accounts the base that every business app posts to.
- **Decision:**
  - `ModuleDefinition.IsAlwaysOn`. Every new company gets it Active when it is created, and the migration activates it for existing companies.
  - It cannot be disabled (`module.always_on`) and skips the plan gate.
  - Laundry, Retail POS, Restaurant, Gym and Van Sales require it.
  - The Supermarket module was renamed Retail POS (`retail-pos`, coming soon).
  - `BusinessType` was removed; a company has an optional `Industry` from a fixed list.
- **Consequences:**
  - The launcher shows "Active · Included".
  - Settings → Applications shows "Included with every company" in place of a Disable button.

## D-023: Phone rules are mirrored on the client
- **Date / phase:** 8 Dec 2026, v2 rework.
- **Decision:**
  - `frontend/src/shared/phone.ts` holds the supported dial codes, digit counts and flags, copying backend `Countries` and `PhoneNumbers`.
  - The sign-up form validates and guesses the default country from the browser's time zone, then its locale region, falling back to +91.
  - The server re-validates every number.
  - `GET /api/companies/countries` also returns `dialCode`, `phoneDigits` and `taxNumberLabel`, so the two copies can be compared.
- **Consequences:**
  - Adding a country means changing both copies.
  - The client copy is static so that sign-up needs no request before it can validate.

## D-024: The launcher shows every app in one grid, also before the first company
- **Date / phase:** 8 Dec 2026, v2 rework. Supersedes D-019, following the v2 Figma launcher.
- **Decision:**
  - One grid in catalogue order, headed "N active · M available applications". The card states are:
    - Active · Included (Inventory & Accounts);
    - Active, with Open;
    - Not enabled, with "Set up", which asks for confirmation and is shown only to users with `modules.manage`;
    - Not in your plan;
    - Coming soon.
  - With no company, the company card shows "Create your first company" and the app cards are disabled ("Create a company first").
  - The cards come from `GET /api/modules/catalogue`, which needs a signed-in user but no company.
  - Companies are created in a modal on the launcher. The `/onboarding` wizard was removed.
  - `POST /api/companies` returns `{ company, session }`. The new company's session becomes current, so it is selected right away.

## D-025: Sign-up UI follows Figma "Complete Your Account"
- **Date / phase:** 8 Dec 2026, v2 rework.
- **Decision:**
  - Password rules are in `shared/password.ts`, the same as backend `PasswordPolicy`, and staff passwords use them too. A strength meter and checklist show progress.
  - "Apply" on the referral code only checks the format (4–20 letters and digits) and confirms it. No referral programme exists yet.
  - After submit, a "Setting up your account" dialog shows for at least one second, then "Account Created" with "Continue to Dashboard". On an error the dialog closes and the typed values stay.
  - The "Verified" email badge is behind `featureFlags.emailVerification`, which is off until email verification exists.

## D-026: Qatar and Kuwait have no VAT yet
- **Date / phase:** 8 Dec 2026, v2 rework.
- **Context:** Qatar and Kuwait have not introduced VAT, but spec v2 lists them as GCC countries.
- **Decision:**
  - Their tax mode is `None`. The tax-number field is still offered, labelled "TRN", for when VAT arrives.
  - The other GCC countries use `GCCVAT`, and India uses `IndiaGST` (GSTIN).
- **Consequences:** when either country introduces VAT, change its row in `Countries.cs`. Existing companies then need their tax mode updated.

## D-027: The tax engine is a pure Core library
- **Date / phase:** 8 Dec 2026, Phase 3.
- **Context:** spec 5.2 asks for one `Calculate` method that every module uses and that is fully unit-tested.
- **Decision:**
  - `PosSaas.Tax` is a Core class library with no database or HTTP code, referencing only SharedKernel. It holds `TaxCalculator.Calculate(lines, billDiscount, context)`, the GST slabs, GCC VAT rates, Indian GST state codes and the GSTIN/TRN checks.
  - `TaxService` in Tenancy builds the context from the company's settings and the customer's state or GSTIN, and is exposed at `POST /api/tax/calculate`.
  - Rounding:
    - Every line amount is rounded to 2 places, half away from zero.
    - A bill discount is shared across lines in proportion to their net amounts, and the last line takes the rounding remainder.
    - With exclusive prices, CGST and SGST are each charged at half the rate and rounded separately, so they are always equal.
    - With inclusive prices, the price fixes the tax: CGST takes the rounded half and SGST the rest.
  - Cash rounding (to 1 or 0.25) is not done yet; `RoundingAdjustment` is always 0.
- **Consequences:** a module never calculates tax itself; it calls `TaxService`.

## D-028: Company settings live in Tenancy; members can read them
- **Date / phase:** 8 Dec 2026, Phase 3.
- **Decision:**
  - **Where things are stored:**
    - Profile fields (phone, email, GSTIN/TRN, the GST state taken from the GSTIN, logo) are on `Company`.
    - Tax, receipt and financial-year settings are in one `CompanySettings` row per company.
    - Numbering rules and payment methods have their own tables.
  - **Access:**
    - Every member can read settings (receipts and payments need them).
    - Changing them needs `settings.company.manage`.
  - **Tax mode:** a company can only choose between its country's regime (GST in India, VAT in the GCC) and None (not registered).
- **Consequences:** the migration backfilled settings and payment methods for companies created before Phase 3.

## D-029: Document numbers come from an atomic upsert
- **Date / phase:** 8 Dec 2026, Phase 3.
- **Decision:**
  - **How a number is taken:** `IDocumentNumbers.NextAsync` runs a single `INSERT … ON CONFLICT DO UPDATE … RETURNING` on `tenancy.document_sequences`. The key is (company, branch, document type, financial year).
  - **Format:** `{prefix}-{branch}-{year}-{number}`. The branch and year parts are optional, and the number is padded to 4–8 digits.
  - **Year label:** `2627` for a year that runs April to March; a calendar year is labelled `2026`.
  - **Dates and defaults:** the date is converted to the company's time zone, and the financial year starts in April in India and in January elsewhere.
  - **Document types:** modules register their types and default prefixes with `AddDocumentTypes`, the same way they register permissions.
- **Consequences:**
  - A number taken in a transaction that later fails is not reused, so a sequence can have gaps.
  - Temporary offline numbers (spec 5.3) come with offline mode.

## D-030: Customer phones are normalized and unique per company
- **Date / phase:** 8 Dec 2026, Phase 3.
- **Decision:**
  - A phone is stored as digits only. An international number keeps its leading `+`; a local number loses a single trunk `0`. It must have 6–15 digits.
  - The phone is unique among a company's live (not soft-deleted) customers.
  - Search matches part of the phone (3 or more digits) or part of the name or email.
  - The UI shows local numbers with the company's dial code.
- **Consequences:** `050 123 4567` and `501234567` are the same customer.

## D-031: Customer credit is a port until Accounts exists
- **Date / phase:** 8 Dec 2026, Phase 3.
- **Decision:**
  - `Customer.Balance` holds what the customer owes, but it is never edited directly. Postings from Accounts (Phase 5) will maintain it through `ICustomerLedger`.
  - For now `ICustomerLedger` only reads the balance and checks it against the credit limit.
  - Setting a credit limit is a separate endpoint behind the new permission `customers.credit_limit`, granted to Manager by default.
  - Customer changes are not pushed to CRMs inline. That happens through the outbox when the Zoho integration is built.

## D-032: Uploaded files go through IFileStorage
- **Date / phase:** 8 Dec 2026, Phase 3.
- **Decision:**
  - `IFileStorage` (SharedKernel) is implemented by local-disk storage under `Storage:RootPath`, which defaults to `App_Data/uploads` and is ignored by git.
  - **Logo checks:** a logo must be 512 KB or smaller and is checked by its first bytes. Only PNG, JPEG and WebP are accepted; SVG is refused because it can carry script.
  - **Serving:** logos are served publicly at `/api/company-logos/{company}/{random name}`, because shared receipt links need them, and cached for a year.
- **Consequences:** moving to cloud storage only means writing another `IFileStorage` implementation.

## D-033: Maximum discount per role
- **Date / phase:** 8 Dec 2026, Phase 3.
- **Decision:**
  - `Role.MaxDiscountPercent` (0–100) defaults to Owner 100, Manager 50, Cashier 10, Waiter 5 and Staff 0.
  - The Owner's limit is fixed. Owners and managers with `roles.manage` change the others.
  - The user's limit is shown in `/auth/me` for the UI.
  - The server will enforce it when the POS records discounts.

## D-034: The stock ledger and the weighted average
- **Date / phase:** 9 Dec 2026, Phase 4.
- **Decision:**
  - **Ledger and snapshot:**
    - Every stock movement appends a row to `inventory.stock_transactions` (never updated or deleted).
    - The same transaction updates the snapshot `inventory.item_stocks` (quantity, average cost, value per branch and item).
  - **Locking:** `StockLedger.ApplyAsync` creates any missing snapshot rows with `INSERT … ON CONFLICT DO NOTHING`, then locks them with `SELECT … FOR UPDATE ORDER BY Id`. The fixed order means two postings that touch the same items wait for each other instead of deadlocking.
  - **Weighted average:**
    - Stock coming in is averaged in.
    - Stock going out leaves at the current average, which is stored on the line.
    - When the stock was zero or negative, the incoming cost becomes the new average.
    - When nothing ever had a cost, the item's purchase price is used.
  - **Purchase cost:**
    - The cost taken into stock is the taxable amount, without tax (input tax is recoverable), divided by the base quantity including free goods.
    - Alternate units are converted to the base unit by their factor.
  - **Negative stock:** allowed (spec 5.12). The movement is flagged `WentNegative`, and the document response lists the items affected.
- **Consequences:** sales (Laundry, Retail POS) post through the same engine and get the cost of goods sold from it. FIFO, batches and expiry are left for later (see D-036).

## D-035: Posting is a one-way, idempotent step
- **Date / phase:** 9 Dec 2026, Phase 4.
- **Decision:**
  - **Claiming the document:** posting first runs `UPDATE … SET Status = 'Posting' WHERE Status = 'Draft'` in the posting transaction. Only the request that wins the claim moves stock; any other gets the posted document back, or a conflict while the winner is still running.
  - **After posting:**
    - Posted documents are read-only.
    - Only drafts can be deleted.
  - **Numbers:** a document gets its number (`PI-BR1-2026-000012`) when the draft is first saved, so a deleted draft leaves a gap in the sequence.
  - **Duplicate check:** a purchase invoice whose supplier invoice number is already used for that supplier (any case) needs `confirmDuplicate` to post. The UI shows the Figma "Possible Duplicate Invoice" dialog.
- **Consequences:** cancelling a posted document ("authorised manager only" in Figma) needs reversing entries, so it waits for Accounts (Phase 5).

## D-036: No batch, expiry or FIFO yet
- **Date / phase:** 9 Dec 2026, Phase 4.
- **Context:** the Figma purchase invoice shows Batch and Expiry columns, but spec 5.12 says "FIFO/batch/expiry later".
- **Decision:**
  - Purchase lines have no batch or expiry fields yet.
  - The "Add Products" dialog adds a second line for the same product only when the unit differs. Otherwise a scan adds one to the existing line.
- **Consequences:** adding batches later means a batch table and a batch id on stock movements. The weighted average stays the default.

## D-037: Inventory postings raise events through the outbox
- **Date / phase:** 9 Dec 2026, Phase 4.
- **Decision:**
  - `IEventOutbox` (SharedKernel) writes domain events to `infra.outbox_messages` in the same transaction as the posting. The events are `PurchaseInvoicePosted`, `PurchaseReturnPosted`, `StockTransferred`, `StockAdjusted` and `OpeningStockRecorded`, each with the stock lines' quantities, costs and values.
  - The outbox worker does not dispatch them yet.
- **Consequences:** Phase 5 subscribes to these events to create journal entries (inventory, input tax, payables, adjustment losses).

## D-038: Units, alternate units and barcodes
- **Date / phase:** 9 Dec 2026, Phase 4.
- **Decision:**
  - **Units:** come from a fixed list (PCS, KG, L, CTN, …).
  - **Base unit:** every item has one, which stock is counted in. Up to five alternate units each have a factor (the number of base units in one) and an optional selling price.
  - **Barcodes:** unique per company. A barcode can belong to an alternate unit, so scanning a carton's barcode adds a carton.
  - **Locked fields:** after an item has stock movements, its type and base unit cannot change.
- **Consequences:** a company-defined units list can replace the fixed list later without changing documents, which store the unit code and its factor.

## D-039: The supplier balance is kept on the supplier until Accounts
- **Date / phase:** 9 Dec 2026, Phase 4.
- **Decision:**
  - `Supplier.Balance` = opening balance + posted invoices − posted returns. It is updated inside the posting transaction with an atomic SQL increment.
  - Supplier payments are not recorded yet.
- **Consequences:** Phase 5 moves payables into the supplier ledger and records payments. This balance then becomes a read model of the ledger.

## D-040: Report exports
- **Date / phase:** 9 Dec 2026, Phase 4.
- **Decision:**
  - **CSV:** inventory reports return CSV with `?format=csv`. The file has a UTF-8 BOM (so Excel reads Arabic correctly) and invariant number and date formats. Cells starting with `= + - @` are prefixed with an apostrophe so they can't run as spreadsheet formulas.
  - **PDF:** made from the browser's print dialog; the app shell is hidden when printing.
  - **Row limit:** reports return at most 10,000 rows.
- **Consequences:** a server-side PDF (e.g. QuestPDF) can be added when invoices need a fixed layout (spec 5.8).

## D-041: Never put IgnoreQueryFilters in a join
- **Date / phase:** 9 Dec 2026, Phase 4.
- **Context:** EF Core's `IgnoreQueryFilters()` turns off the filters for the *whole* query, not just for the table it is called on. A report that joined a table with it showed other companies' purchases. A test caught this before it was committed.
- **Decision:**
  - `IgnoreQueryFilters()` is used only on a query with its own explicit `TenantId == context.TenantId` condition (for example, to read soft-deleted rows), and never inside a join.
  - Reports rely on the normal filters.
- **Consequences:** reviews should check every `IgnoreQueryFilters()` for an explicit tenant condition.

## D-042: Sales invoices live in Inventory & Accounts until POS sales arrive
- **Date / phase:** 10 Dec 2026, Phase 4B (added on request between Phases 4 and 5).
- **Context:** the spec has back-office sales in Accounts (Phase 5) and counter sales in Retail POS (Phase 7). Users needed to sell stock now.
- **Decision:**
  - Sales invoices are a document of the Inventory & Accounts module (schema `sales`). Numbers use the existing `sales.invoice` numbering rule.
  - Draft → post, like purchase invoices. Posting is idempotent (atomic claim), takes stock out at the branch's average cost (stock may go below zero, with a warning, as in Phase 4), stores the cost on each line, records the payments and writes `SalesInvoicePosted` to the outbox for Accounts.
  - Prices start at the item's selling price (an alternate unit's own price, else base price × factor). The server recalculates every amount with the tax engine.
  - Posted invoices are read-only; cancelling and credit notes come with Accounts.
- **Consequences:** Phase 5 consumes `SalesInvoicePosted` for the sales journal and receivables. Retail POS (Phase 7) should reuse the same posting rules rather than add a second sales path.

## D-043: The unpaid rest of a sale is the customer's credit
- **Date / phase:** 10 Dec 2026, Phase 4B.
- **Decision:**
  - Payments are chosen from active payment methods except `Credit`; their total cannot exceed the invoice. Cash can be over-tendered on screen; the change is taken off before posting.
  - Whatever is unpaid is charged to the customer's account through `ICustomerLedger.ChargeAsync` (an atomic balance increment in the same transaction), after `CheckCreditAsync` passes the credit limit.
  - A walk-in buyer (no saved customer) must pay in full (`sales.walk_in_must_pay`).
- **Consequences:** customer receipts and the receivables ledger are Phase 5. The customer balance then becomes a read model of that ledger, as with suppliers (D-039).

## D-044: The role's discount limit is enforced by the server
- **Date / phase:** 10 Dec 2026, Phase 4B.
- **Decision:**
  - `IUserDiscountLimit` (SharedKernel) gives the signed-in user's `MaxDiscountPercent` from their role (Owner: 100). Identity implements it, so modules never reference Identity.
  - On save and post, each line discount and the bill discount, as a percent of the amount they apply to, must be within the limit; otherwise `validation.discount_over_limit` with the limit in the error args.
- **Consequences:** the POS (Phase 7) uses the same check. A manager-override flow (PIN) is not built.

## D-045: Sales permissions
- **Date / phase:** 10 Dec 2026, Phase 4B.
- **Decision:** `sales.invoices.manage` (create, edit and delete drafts) and `sales.invoices.post` (post and take payment), group "sales", granted to Manager and Cashier. The migration `Phase4bSalesInvoices` grants them to existing roles. The sales register is part of the inventory reports (`inventory.reports.view`).

## D-046: The ERP screens branch is merged onto Phases 1–4B; stock locations are a master only
- **Date / phase:** 12 Dec 2026, Phase 5 (ERP screens merge).
- **Context:** the designer's ERP screens (branch `feature/businesshub-inventory-settings`, built from Phase 0) are merged onto Phases 1–4B (branch `phase-5-erp-merge`). The designer's screens keep their look; the server work of Phases 1–4B stays.
- **Decision:**
  - **Frontend:** the designer's branch as it is. Login and sign-up use the Figma auth screens, since the designer's branch had none. Screens are wired to the server one group at a time. Where a screen has no designed add/edit form (the shared Master list), a dialog in the same style is added.
  - **Backend:** both lines kept. Company creation accepts the creation screen's fields and creates the financial year and voucher series. The feature branch's nine Phase-0 migrations are replaced by one on the current schema, plus a backfill for existing companies.
  - **Branch scope:** voucher series and financial years use the membership's branch access (`AllBranches` / `CanAccessBranch`), not the session's working branch, which every v2 session has.
  - **Categories** gain a parent (no loops) and an active flag.
  - **Stock locations** (code `LOC-001`…, branch, type, status) are a master for now. Stock is still kept per branch; moving stock between locations inside a branch is not built.
- **Consequences:** quantities per location need a later change to the stock ledger (an optional location on stock moves and balances).
