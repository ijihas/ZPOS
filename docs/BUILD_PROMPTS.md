# BusinessHub — Step-by-step Build Prompts (Laundry MVP)

How to use:
1. Put `PRODUCT_SPEC.md` at `docs/PRODUCT_SPEC.md` in the repo and commit it.
2. Run the prompts **in order**, one per Claude Code session (or `/clear` between phases).
3. After each phase: run the app, check it yourself, then `git commit` before the next phase.
4. If a phase is too big, tell Claude: "Do the backend part only first," then the frontend part.

Target: Laundry MVP by **31 December 2026**. Phases 1–8 are MVP. Phase 9 is polish and launch prep.

---

## Prompt 0 — Session rules (paste at the start of EVERY phase, above the phase prompt)

```markdown
You are building BusinessHub, a multi-tenant SaaS (ASP.NET Core .NET 10 modular monolith + PostgreSQL +
React/TypeScript/Vite/Tailwind). The full product spec is in docs/PRODUCT_SPEC.md — read the sections
named in this phase before writing code, and follow its architecture rules (section 3) strictly.

Working rules:
- Read the current code first; extend what exists, do not recreate or duplicate.
- Keep Core free of references to Modules/Integrations. Every company-owned entity inherits BaseEntity.
- All money is decimal. The server recalculates prices, tax and totals.
- All UI text goes through i18n (en + ar), use logical Tailwind classes for RTL, follow the compact
  design scale in spec section 8.
- Add EF Core migrations with clear names; never edit an applied migration.
- Write unit tests for business rules and integration tests for main endpoints.
- Do only this phase. If something from a later phase is needed, add a minimal stub and note it.
- Finish by running: dotnet build, dotnet test, npm run build — all must pass. Then list what you built,
  any assumptions, and anything left incomplete.
```

---

## Phase 0 — Align the existing skeleton with the spec

```markdown
# Phase 0: Align skeleton with docs/PRODUCT_SPEC.md
Read the whole spec. Then review the existing repo (backend/ and frontend/) and:
1. Produce docs/GAP_REPORT.md: what already matches, what is missing, what conflicts with the spec.
2. Fix structural conflicts only (no features yet):
   - Laundry is the MVP module. Keep Supermarket, Restaurant, Waiter, Gym, VanSales, Crm as minimal
     stub modules (registered, "Coming soon", no endpoints beyond /ping).
   - Ensure SharedKernel / Infrastructure / Core / Modules / Integrations dependency rules hold.
   - Ensure BaseEntity has Id, TenantId, CreatedAt, UpdatedAt, CreatedByUserId, IsDeleted (soft delete)
     and the global filters handle TenantId + IsDeleted.
   - Add Serilog, global problem-details exception handling, /health.
   - Add docs/DECISIONS.md to record architecture decisions from now on.
3. Do not build features from later phases.
Done when the build and tests pass and GAP_REPORT.md is written.
```

---

## Phase 1 — Identity, companies, branches, roles, plans (backend)

```markdown
# Phase 1: Accounts, companies, branches, roles, plans — BACKEND
Read spec sections 3, 4 (all), 5.13.

Build in Core projects (Identity, Tenancy, ModuleRegistry, Subscriptions):
- Entities from spec 4.2 and 4.6: User, Company, Branch, UserCompanyMembership, UserBranchAccess,
  Role, RolePermission, CompanyModule, Plan, CompanySubscription, RefreshToken, AuditLog.
- Auth endpoints: POST /api/auth/signup, /login, /refresh, /logout, /select-company,
  /pin-login (device already signed into a branch), GET /api/auth/me.
  JWT 15 min + rotating refresh token 30 days; password hashing with the ASP.NET Core Identity hasher;
  login rate limiting; PIN hashed with lockout after 5 failures.
- Onboarding: POST /api/companies (name, business type, country, currency, timezone, tax no.) →
  creates company, head-office branch, system roles with default permissions (Owner, Manager,
  Cashier, Waiter, Staff), Owner membership for the creator, enables the module for the business
  type (Laundry → laundry; other types rejected as "coming soon"), starts a 14-day Trial subscription.
- Companies: GET /api/companies/mine (with business type, plan, active app count, active users, status).
- Branches: CRUD under /api/branches (respect plan MaxBranches; exactly one head office).
- Users/staff: invite or create staff for a company (email or username + PIN), assign role and branches,
  deactivate; respect plan MaxUsers.
- Roles: list roles + permissions, edit permissions of non-Owner roles.
- Module registry: GET /api/modules, POST /api/modules/{key}/enable|disable (plan + dependency checks).
- Authorization: permission-based policies ("laundry.order.create" etc.), branch access check helper,
  head-office (AllBranches) visibility.
- Tenant middleware: company_id from JWT, verify active membership and company not Suspended.
- Platform admin API (/api/admin/*, IsPlatformAdmin only): list/search companies, suspend/reactivate,
  assign plan + dates, basic stats.
- Seed: plans (Trial, Starter, Professional), one platform admin from configuration, and a demo owner with
  company "Fresh Clean Laundry" (India, INR, GST) with 2 branches and demo staff.
- Audit log entries for role changes, staff changes, plan changes, suspensions.

Tests: tenant isolation (user of company A cannot read company B), plan limits, PIN lockout,
refresh rotation, permission checks.
```

---

## Phase 2 — App shell, auth screens, onboarding, launcher (frontend)

```markdown
# Phase 2: App shell, auth, onboarding, launcher — FRONTEND
Read spec sections 4.1, 4.3, 4.4, 5.13, 8. Use the Application Launcher screenshot (attached) as the
design reference. Connect to the Phase 1 API (replace any mock data layer).

Build:
- Auth: Sign up, Log in, Forgot password (UI + API stub), token refresh handling, logout.
- Onboarding wizard after first signup: company details → country/currency/timezone/tax → done.
  Business types: Laundry selectable; Supermarket, Restaurant, Gym, Van Sales show "Coming soon".
- Application Launcher (compact design): company selector, create company, company summary row,
  module cards with Active / Not enabled / Coming soon, open module.
- App shell inside a company: top bar (company + branch switcher, notifications bell, language switch
  English/العربية, user menu), sidebar driven by active modules and permissions.
- Settings area skeleton: Company profile, Branches, Staff & roles (list/create/edit, set PIN,
  assign branches), Modules, Subscription (plan + trial days left, read-only).
- POS PIN switch screen: on a branch device, quick user switch by 4-digit PIN.
- i18n: all strings in en/ar JSON; Arabic switches to RTL instantly; numbers/dates via Intl with company
  timezone.
- Route guards: logged in, company selected, module active, permission present.
- Loading skeletons, empty states, toast notifications, form validation (react-hook-form + zod).
```

---

## Phase 3 — Settings, tax engine, numbering, customers & credit

```markdown
# Phase 3: Settings, tax engine, numbering, customers & credit — BACKEND + FRONTEND
Read spec sections 5.1, 5.2, 5.3, 5.4, 5.5, 5.6.

Backend:
- Company settings: business profile, logo upload, address, receipt settings (header/footer text,
  show tax breakdown, bilingual), languages.
- Tax engine in Core (pure, fully unit-tested):
  - TaxMode IndiaGST: rates per item/service, HSN/SAC, intra-state CGST+SGST split, inter-state IGST,
    customer GSTIN optional.
  - TaxMode GCCVAT: country rate (configurable), TRN on invoices.
  - Inclusive vs exclusive pricing per company; line rounding; tax summary per rate.
  - One method: Calculate(lines, discounts, context) → totals + tax breakdown.
- Document numbering service: per branch, per document type, per financial year, configurable prefix,
  concurrency-safe.
- Customers: CRUD, search by phone/name (fast, indexed), addresses, GSTIN/TRN, tags, notes.
- Customer credit ledger: charges, payments, balance, optional credit limit; receive payment against
  outstanding balance.
- Payment methods list per company (Cash, Card, UPI, Bank transfer, Wallet, Credit).
- Discount rules: max discount % per role.

Frontend:
- Settings pages: Business profile, Tax settings (GST or VAT, inclusive/exclusive, rates),
  Receipt settings with live preview, Numbering, Payment methods.
- Customers: list, search, create/edit, detail with order history placeholder and credit ledger,
  "receive payment" dialog.

Tests: tax calculations for India intra/inter-state, inclusive/exclusive, GCC VAT; numbering under
concurrency; credit ledger balance.
```

---

## Phase 4 — Laundry price list

```markdown
# Phase 4: Laundry price list — BACKEND + FRONTEND
Read spec section 6.1 (and 5.2 for tax).

Backend (PosSaas.Modules.Laundry):
- GarmentType (name en/ar, category, icon/image, sort order, active).
- ServiceType (name en/ar, default turnaround hours, active).
- PriceMatrix: garment × service → price, tax rate, SAC/HSN; company default + optional branch override.
- Express rules (surcharge % or fixed, turnaround hours) and Add-ons (name, price, tax).
- Endpoints for CRUD, bulk update prices (%, fixed), and GET /api/laundry/pricelist?branchId=
  returning the effective price list (used by POS and offline cache).
- Seed a realistic default price list for India and for GCC (e.g. Kandura, Abaya, Shirt, Trousers,
  Saree, Suit 2-pc, Bedsheet, Blanket × Wash & Iron, Dry Clean, Press only, Wash & Fold).

Frontend:
- Price list management: garments, services, matrix grid editor (inline editing, branch override toggle),
  express rules, add-ons, bulk price update, import/export CSV.
```

---

## Phase 5 — Laundry POS: order intake, payments, receipts, tags

```markdown
# Phase 5: Laundry order intake (POS), payments, receipts, tags — BACKEND + FRONTEND
Read spec sections 5.5, 5.6, 5.8, 5.9, 6.2. Use the Figma billing screen if provided.

Backend:
- LaundryOrder (customer, branch, pieces, express, due date, delivery type, address, delivery charge,
  notes, totals, tax breakdown, status, payment status, balance) and LaundryOrderPiece (garment, service,
  add-ons, tag number "123-1/5", notes, damage photo url, status).
- Create order: server recalculates prices, discounts (role limit), tax, totals; assigns order number
  and tag numbers; records payments (split, partial/advance, credit on account) in Core payments.
- Due-date rules from service turnaround + express.
- Receipt data endpoint + public receipt link /r/{token} (unguessable token, read-only page).
- Audit log for discounts above threshold and price overrides.

Frontend (POS screen, fast and touch/keyboard friendly):
- Customer search/quick-create by phone.
- Garment quick-pick grid → service → quantity; per-piece notes, damage photo; add-ons; express toggle.
- Cart summary with tax breakdown, discounts, due date picker, delivery type.
- Payment dialog: methods, split, advance/partial, credit, change calculation.
- After save: print 80 mm receipt, print garment tags (thermal label layout), A4 invoice PDF,
  "Send on WhatsApp" (wa.me link with receipt URL and message in the customer's language).
- Keyboard shortcuts (F2 search customer, F9 pay, Ctrl+P print), barcode scanner input support.
```

---

## Phase 6 — Laundry order lifecycle, board, delivery, notifications

```markdown
# Phase 6: Order lifecycle, orders board, delivery, notifications — BACKEND + FRONTEND
Read spec sections 5.10, 6.3, 6.4.

Backend:
- Status flow per piece and per order: Received → Processing (Washing / Dry cleaning / Ironing) → Ready →
  Out for delivery → Delivered; Cancelled with reason (permission). Order becomes Ready when all pieces
  are Ready.
- Status update by tag/receipt code (scan), bulk status update, status history timeline.
- Delivery & collection: assign staff, today's delivery/collection list, collect balance, mark delivered,
  record receiver name.
- Rewash/complaint: reopen pieces with reason, no charge.
- Overdue detection; unclaimed orders (ready but not collected after N days, configurable).
- Notifications entity + SignalR push (group per company/branch/user) on Ready, overdue, cancellations.

Frontend:
- Orders board (Kanban by status, drag to change status when permitted) and orders list with filters.
- Order detail: pieces, tags, timeline, payments, reprint, share, cancel, rewash.
- Scan station page: scan tag → show piece → one-tap next status.
- Delivery page for staff (mobile-friendly): today's deliveries/collections, call/WhatsApp customer,
  collect payment, mark delivered.
- "Order ready" → one-click WhatsApp message with balance amount.
- Notification bell with live updates.
```

---

## Phase 7 — Shifts, day-end, dashboards, reports

```markdown
# Phase 7: Shifts, day-end closing, dashboards, reports — BACKEND + FRONTEND
Read spec sections 5.7, 5.11.

Backend:
- Shifts: open with opening cash, cash in/out entries with reason, close with counted cash → expected vs
  counted difference, manager approval. One open shift per cashier per branch; payments link to shift.
- Day-end report per branch.
- Reports (branch filter, date range, head-office consolidated view): sales summary by day/branch/method,
  GST report (CGST/SGST/IGST by rate, B2B with GSTIN) and VAT summary, orders by status, overdue and
  unclaimed orders, customer outstanding balances, staff performance (orders created, pieces processed).
- CSV and PDF export.

Frontend:
- Shift open/close flows in POS, cash in/out dialog, shift history.
- Laundry dashboard: today's orders, ready for pickup, overdue, revenue today, pending payments,
  small charts (follow the compact design).
- Reports pages with filters, tables, totals, export buttons.
```

---

## Phase 8 — Offline mode and PWA

```markdown
# Phase 8: Offline-first POS and PWA — BACKEND + FRONTEND
Read spec sections 3 (rules 7–8) and 5.14.

Frontend:
- PWA (vite-plugin-pwa): installable, app shell + assets cached, update prompt.
- Dexie DB: price list, garments/services, recent customers (last 2,000), open branch orders,
  settings needed for receipts, outbox table.
- Offline actions: create customer, create order, take payment, update piece/order status, open/close shift.
  Each writes to the outbox with a client UUID and timestamp; UI uses local data immediately.
- Temporary document numbers offline; replaced by final numbers after sync.
- Sync engine: push outbox in order when online (retry with backoff), pull changes since last sync,
  online/offline indicator, pending count, conflict list for managers.
- Offline receipt printing with temporary number and lookup code.

Backend:
- POST /api/sync/push (batch, idempotent by client UUID, ordered by timestamp, server recalculates
  totals, returns final ids/numbers and any rejections).
- GET /api/sync/pull?since= (changes for the branch: orders, customers, price list, settings).
- Conflict rules: server wins on prices/totals; status changes applied in timestamp order.

Tests: duplicate push is ignored; orders created offline get correct final numbers; price changes while
offline are recalculated by the server.
```

---

## Phase 9 — Super-admin UI, hardening, demo, launch prep

```markdown
# Phase 9: Platform admin UI, hardening, demo data, launch prep — BACKEND + FRONTEND
Read spec sections 4.5, 4.6, 9.

- Platform admin UI (/admin): companies list/search/filter, company detail (branches, users, modules,
  subscription), suspend/reactivate, assign plan and dates, platform stats.
- Enforce plan limits in UI (upgrade messages) and trial expiry banner; read-only mode when expired.
- Security review: authorization on every endpoint, tenant isolation tests for all modules, rate limits,
  CORS, secrets, file upload validation, public receipt links.
- Performance: indexes for TenantId + status/branch/date/phone; test order search with 100k orders.
- Error/empty/loading states everywhere; full Arabic/RTL pass on every screen; 1366×768 layout pass.
- Demo seed script: realistic laundry company (India and a GCC one) with 2 months of orders for client demos.
- docs/USER_GUIDE.md (short, for shop owners) and updated README (setup, run, migrate, seed).
- Final: list known gaps and recommended next steps (Supermarket module, integrations, AI assistant).
```

---

## After the MVP (prompts to write later, using the same pattern)
Supermarket POS + inventory → Restaurant + Waiter → Van Sales → Gym → CRM → Zoho CRM integration →
AI assistant (phase 2) → E-invoicing → Online subscription payments → Hosting & deployment.
