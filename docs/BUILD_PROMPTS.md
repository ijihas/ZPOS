# BusinessHub — Step-by-step Build Prompts (v2)

How to use:
1. Keep `docs/PRODUCT_SPEC.md` (v2) in the repo and commit it. Put the "Session rules" text in `CLAUDE.md`.
2. Run the phases **in order**, one Claude Code session each (or `/clear` between phases).
3. After each phase: run the app, check it yourself, `git commit`, and mark the phase done here.
4. If a phase is too big, tell Claude: "Do the backend part only first," then the frontend part.

Order (v2): platform → signup flow → core settings → **Inventory & Accounts** → Laundry → shifts/reports →
offline → admin/hardening.
Target for the MVP: **31 December 2026**.

Figma file (screens for Phase 2):
`https://www.figma.com/design/fUa7nroReE7ItjlRC1diy1/Untitled`
If Claude Code has the Figma connector, it can open the node ids listed in Phase 2. If not, export those
frames as PNGs into `docs/design/` and attach them.

---

## Session rules (put in CLAUDE.md, or paste above each phase)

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

## Phase 0 — Align the existing skeleton with the spec (v2)

```markdown
# Phase 0: Align skeleton with docs/PRODUCT_SPEC.md (v2)
Read the whole spec. Then review the existing repo (backend/ and frontend/) and:
1. Write docs/GAP_REPORT.md: what already matches, what is missing, what conflicts with the spec.
2. Fix structural conflicts only (no features yet):
   - Rename the Supermarket module to Inventory & Accounts: project PosSaas.Modules.InventoryAccounts,
     module key "inventory-accounts", launcher card "Inventory & Accounts — Products, stock, purchases
     and accounting". Mark it as an always-on module (cannot be disabled).
   - Keep Laundry as the first sales module. Keep Retail POS (new stub, key "retail-pos"), Restaurant,
     Waiter, Gym, VanSales, Crm as minimal stub modules ("Coming soon", only /ping).
   - Ensure SharedKernel / Infrastructure / Core / Modules / Integrations dependency rules hold.
   - BaseEntity: Id, TenantId, CreatedAt, UpdatedAt, CreatedByUserId, IsDeleted (soft delete); global
     filters handle TenantId + IsDeleted.
   - Add Serilog, global problem-details exception handling, /health.
   - Add docs/DECISIONS.md and record the decisions from spec v2 (signup without company, Inventory &
     Accounts always on, build order).
3. Do not build features from later phases.
Done when the build and tests pass and GAP_REPORT.md is written.
```

---

## Phase 1 — Accounts, signup, companies, branches, roles, plans (backend)

```markdown
# Phase 1: Signup, companies, branches, roles, plans — BACKEND
Read spec sections 3, 4 (all), 5.13.

Signup (spec 4.1 step 1):
- POST /api/auth/signup { businessName, email, phoneCountryCode, phone, whatsAppSameAsPhone,
  whatsAppCountryCode, whatsAppNumber, password, confirmPassword, referralCode?, preferredLanguage }.
- Validation (localized en/ar): required fields; email format and unique (case-insensitive) — only email is
  unique; phone digits valid for the chosen country code; password ≥ 8 chars with uppercase, lowercase,
  number and special character; confirm matches; referral code format only (A–Z, 0–9, 4–20 chars).
- Creates the User only (no company). EmailVerified = false (verification is a later feature flag).
- Returns access token + sets refresh token cookie, so the user is logged in right away.
- Rate limit signup per IP.

Auth: POST /api/auth/login, /refresh (rotating refresh token in httpOnly cookie), /logout,
/select-company, /pin-login; GET /api/auth/me (includes businessName and companies count).
JWT 15 min, refresh 30 days, Identity password hasher, login rate limiting, PIN lockout after 5 failures.

Companies (spec 4.1 step 5):
- POST /api/companies { name, country, currency, timezone, industry?, taxRegistrationNo?, address? }:
  - currency/timezone default from country; TaxMode from country (India → IndiaGST, GCC → GCCVAT).
  - auto-generates a unique company code (e.g. FMT-001).
  - creates the head-office branch, system roles with default permissions (Owner, Manager, Cashier,
    Waiter, Staff), Owner membership for the creator.
  - enables "inventory-accounts" automatically (always on) and seeds the chart of accounts template for
    the country (stub here — full chart in Phase 5).
  - starts a 14-day Trial subscription.
  - returns the company and a new token with company_id selected.
- GET /api/companies/mine (business type/industry, plan + trial days left, active app count, active users,
  status). Empty list for a new user.
- Branches CRUD (/api/branches) with plan MaxBranches and exactly one head office.
- Staff: create/invite staff for a company (email or username + PIN), assign role + branches, deactivate;
  plan MaxUsers.
- Roles: list/edit permissions of non-Owner roles.
- Modules: GET /api/modules (catalogue + status; inventory-accounts flagged alwaysOn),
  POST /api/modules/{key}/enable|disable (plan + dependency checks; disabling inventory-accounts is rejected).
- Tenant middleware, permission policies, branch access helper, head-office visibility.
- Platform admin API (/api/admin/*): list/search companies, suspend/reactivate, assign plan, stats.
- Seed: plans (Trial, Starter, Professional), platform admin from configuration, a demo user
  (business name "Fresh Mart Trading") with one company and 2 branches for local testing.
- Audit log for signup, company creation, role/staff/plan changes, suspensions.

Tests: signup validation (each password rule, duplicate email, phone format), signup logs the user in,
new user has zero companies, company creation enables inventory-accounts + trial + head office,
inventory-accounts cannot be disabled, tenant isolation, PIN lockout, refresh rotation.
```

---

## Phase 2 — Signup screens, launcher, create company, app shell (frontend)

```markdown
# Phase 2: Signup flow, launcher, create company, app shell — FRONTEND
Read spec sections 4.1, 4.3, 4.4, 5.13, 8. Connect to the Phase 1 API.

Design (Figma file https://www.figma.com/design/fUa7nroReE7ItjlRC1diy1/Untitled):
- 175:229 Complete Your Account — Desktop, 175:230 — Mobile
- 175:233 Creating Account — Desktop, 175:234 — Mobile
- 175:231 Account Created — Desktop, 175:232 — Mobile
- 175:257 Create account button states
- 175:562 Application Launcher — New Account, 175:763 — Mobile
Match these closely (card width ~560px on desktop, page bg #F7F8FA, white card radius 16px, inputs 40px
tall with leading icons, primary #2563EB, success #10B981).

1. Sign up page (/signup) = "Complete Your Account" design, with these changes:
   - Title "Complete Your Account"; hide the "Email Verified" badge and the locked/verified email state
     (keep them in code behind a feature flag `emailVerification` = false).
   - Fields: Business Name*, Email Address* (editable), Phone Number* with country picker (flag + code;
     India +91, UAE +971, Saudi +966, Qatar +974, Oman +968, Kuwait +965, Bahrain +973; default from
     browser locale/timezone, else +91), WhatsApp Number with "Same as phone number" checkbox (checked
     by default → field disabled, grey, mirrors phone), Password* with show/hide, 3-segment strength bar
     and live checklist (8+ chars, uppercase, lowercase, number, special char — circles turn green ✓),
     Confirm Password* with show/hide and mismatch error, Referral Code (Optional tag) with "Apply"
     (format check + "Code applied" state).
   - Create Account button states exactly as 175:257: default, hover, disabled until the form is valid,
     loading "Creating account..." with spinner, success "Account Created" (green).
   - react-hook-form + zod; inline errors under fields; server errors mapped to fields
     (e.g. "This email is already registered" with a link to Sign in).
   - Link under the card: "Already have an account? Sign in".
2. On submit → "Setting up your account" modal (175:233) over the dimmed form, spinner button
   "Creating account..."; keep it visible at least 1 second.
3. On success → "Account Created" modal (175:231): green check in a soft green circle, title,
   "Your account and business profile have been created successfully.", button "Continue to Dashboard →".
   On error → close the modal, show the error, keep the form values.
4. Continue to Dashboard → Application Launcher (user is already logged in).
5. Sign in page (/login) in the same card style: email, password (show/hide), "Remember me",
   "Forgot password?" (UI only for now), Sign in button with the same loading states, link to Sign up.
6. Application Launcher (175:562 layout, compact scale):
   - "Welcome, {businessName}" + subtitle + today's date.
   - New user with no company → empty state inside the company card: "Create your first company" text +
     Create New Company button; application cards visible but disabled with "Create a company first".
   - With companies: company selector, Open Company, Create New Company, company row (code, industry,
     plan/trial "Trial · 12 days left", active applications, active users, status).
   - Application cards: Inventory & Accounts first with "Active · Included" badge (no disable);
     Laundry Management "Set up"; Retail POS, Restaurant POS, Waiter Ordering, Gym, Van Sales, CRM
     "Coming soon" (not clickable).
7. Create New Company modal: company name*, country* (India + GCC), currency* and timezone* (auto-filled
   from country, editable), industry (optional), tax registration no. (label GSTIN for India, TRN for GCC,
   optional), address (optional). On success: toast, company selected, Inventory & Accounts shows Active.
8. Set up Laundry: confirmation modal → enable → card becomes Active with "Open application".
9. App shell inside a company: top bar (company + branch switcher, bell, language switch English/العربية,
   user menu), sidebar from active modules + permissions; settings skeleton (Company profile, Branches,
   Staff & roles, Modules, Subscription read-only).
10. POS PIN switch screen for branch devices.
11. i18n en/ar for every screen above, RTL mirrored, Intl dates; mobile layouts match the Mobile frames.
12. Route guards: logged in, company selected, module active, permission present. Logged-in users visiting
    /signup or /login go to the launcher.
```

---

## Phase 3 — Settings, tax engine, numbering, customers & credit

```markdown
# Phase 3: Settings, tax engine, numbering, customers & credit — BACKEND + FRONTEND
Read spec sections 5.1, 5.2, 5.3, 5.4, 5.5, 5.6.

Backend:
- Company settings: profile, logo upload, address, receipt settings (header/footer, tax breakdown,
  bilingual), languages.
- Tax engine in Core (pure, fully unit-tested): IndiaGST (rates, HSN/SAC, CGST+SGST intra-state, IGST
  inter-state, customer GSTIN) and GCCVAT (country rate, TRN); inclusive/exclusive pricing; line rounding;
  tax summary. One method: Calculate(lines, discounts, context) → totals + breakdown.
- Document numbering: per branch, per document type, per financial year, configurable prefix,
  concurrency-safe.
- Customers: CRUD, fast search by phone/name, addresses, GSTIN/TRN, tags, notes.
- Customer credit: balance and optional credit limit (ledger postings will come from Accounts in Phase 5;
  keep a CustomerLedger service interface now).
- Payment methods per company; max discount % per role.

Frontend:
- Settings: Business profile, Tax settings, Receipt settings with preview, Numbering, Payment methods.
- Customers: list, search, create/edit, detail with history placeholder and balance.

Tests: tax calculations (India intra/inter-state, inclusive/exclusive, GCC VAT), numbering under
concurrency.
```

---

## Phase 4 — Inventory & Accounts: Inventory

```markdown
# Phase 4: Inventory & Accounts — INVENTORY part — BACKEND + FRONTEND
Read spec section 5.12 (Inventory) and 5.2 (tax).

Backend (PosSaas.Modules.InventoryAccounts):
- Items: name en/ar, SKU, barcodes (multiple), category, brand, units + alternate units with conversion,
  item type (Stock / Service / Non-stock), purchase price, selling price, tax rate, HSN/SAC, reorder
  level, image, active. Categories and brands masters.
- Stock: append-only StockTransactions (Opening, Purchase, PurchaseReturn, Sale, SaleReturn, TransferIn,
  TransferOut, Adjustment) + ItemStock snapshot per branch (qty, avg cost, value); weighted average cost;
  cost stored on outgoing lines; negative stock allowed with a warning flag.
- Suppliers: contact, tax no., opening balance, payment terms.
- Purchases: purchase orders (optional), purchase invoices (draft → posted; posting updates stock and
  supplier balance), duplicate supplier-invoice-number warning, purchase returns, attachments.
- Stock transfers between branches (at cost), stock adjustments with reason, opening stock import.
- Raise domain events for every posting (PurchasePosted, StockAdjusted, …) — Accounts (Phase 5) will
  subscribe to them to create journal entries.
- Reports: stock on hand, stock valuation, stock movement, low stock, purchase register. CSV/PDF export.

Frontend (Inventory & Accounts app, sidebar: Items, Suppliers, Purchases, Stock, Reports):
- Product master (list, filters, create/edit with tabs: General, Pricing & Tax, Units, Stock levels).
- Supplier master; purchase invoice screen (select supplier, add products by search or barcode scan,
  qty/price/tax per line, totals, save draft / post, duplicate-invoice warning, import from PO,
  attach documents); purchase list.
- Stock transfer and stock adjustment screens; stock on hand and valuation reports.

Tests: weighted average after several purchases, sale cost uses current average, transfers keep value,
negative stock warning, posting is idempotent.
```

---

## Phase 4B — Inventory & Accounts: Sales invoices (added 10 Dec 2026)

```markdown
# Phase 4B: Sales invoices — BACKEND + FRONTEND
Read spec sections 5.2, 5.4, 5.5, 5.6, 5.8 and 5.12.

Backend (PosSaas.Modules.InventoryAccounts, Sales):
- SalesInvoice (draft → posted, number INV-…) for a customer or a walk-in buyer: lines with item, unit,
  quantity, rate (item selling price), line discount, tax rate; bill discount; totals from the tax engine
  (India: CGST+SGST or IGST from the customer's state / GSTIN; GCC VAT).
- Max discount % per role enforced on the server (spec 5.6).
- Posting: payments by method (split allowed, reference numbers); the unpaid rest goes on the customer's
  credit balance within the credit limit (walk-in buyers pay in full). Stock leaves at average cost and the
  cost is stored on each line. Raise SalesInvoicePosted for Accounts (Phase 5). Idempotent posting.
- Sales register report (CSV).

Frontend (Sales section of Inventory & Accounts):
- Sales invoice list; invoice screen (customer search or walk-in, product search/scan, discounts, totals),
  payment dialog (methods, split, change, credit), printable A4 tax invoice.

Tests: stock leaves at average cost, customer balance and credit limit, role discount limit, walk-in must
pay in full, payments cannot exceed the total, idempotent posting, IGST for another state.
```

---

## Phase 5 — Inventory & Accounts: Accounts

```markdown
# Phase 5: Inventory & Accounts — ACCOUNTS part — BACKEND + FRONTEND
Read spec section 5.12 (Accounts).

Backend:
- Chart of accounts: groups (Assets, Liabilities, Equity, Income, Expenses) and accounts; seed templates
  for India (GST input/output accounts CGST/SGST/IGST) and GCC (VAT input/output); seeded on company
  creation (replace the Phase 1 stub).
- Journal: JournalEntry + JournalLines, always balanced (debit = credit), posted entries are immutable
  (reverse with a new entry), source document reference, financial year, period lock date.
- Posting rules (one class per event): PurchasePosted, PurchaseReturn, StockAdjusted, StockTransfer,
  SalePosted / SalesInvoicePosted (income, tax payable, receivable/cash, COGS + inventory), PaymentReceived, SupplierPayment,
  Expense, ShiftCashIn/Out. Subscribe to module events; never post directly from UI code.
- Manual journals (permission), expenses with categories, cash and bank accounts, receipts from customers,
  payments to suppliers, contra entries.
- Customer and supplier ledgers (replace the Phase 3 CustomerLedger stub), outstanding balances, ageing.
- Reports: day book, account ledger, trial balance, profit & loss, balance sheet, cash/bank book,
  GST report / VAT summary, receivables & payables ageing. CSV/PDF export.

Frontend (Accounts section in the same app):
- Chart of accounts tree; journal entry screen; expenses; receipts and payments; ledgers;
  financial reports with date range and branch filter; period lock setting.

Tests: every posting rule produces balanced entries; trial balance always balances; P&L and balance sheet
tie out on a seeded scenario; period lock blocks back-dated postings.
```

---

## Phase 6 — Laundry price list

```markdown
# Phase 6: Laundry price list — BACKEND + FRONTEND
Read spec section 6.1 and 5.12.

- GarmentType, ServiceType, PriceMatrix (garment × service → price, tax, SAC; company default + branch
  override), Express rules, Add-ons. Each priced combination maps to an Inventory & Accounts item of type
  Service so sales post correctly to Accounts.
- GET /api/laundry/pricelist?branchId= (effective price list for POS and offline cache).
- Seed realistic default price lists for India and GCC.
- Frontend: garments, services, matrix grid editor (inline edit, branch override), express rules,
  add-ons, bulk price update, CSV import/export.
```

---

## Phase 7 — Laundry POS: order intake, payments, receipts, tags

```markdown
# Phase 7: Laundry order intake (POS), payments, receipts, tags — BACKEND + FRONTEND
Read spec sections 5.5, 5.6, 5.8, 5.9, 6.2.

Backend:
- LaundryOrder + LaundryOrderPiece (tag numbers "123-1/5"), server-side pricing, discounts (role limit),
  tax, totals, numbering, due-date rules, delivery type/charge.
- Payments: split, advance/partial, credit on account. Raise SalePosted / PaymentReceived events so
  Accounts posts income, tax, receivables and cash automatically.
- Receipt data endpoint + public receipt link /r/{token}.
- Audit log for large discounts and price overrides.

Frontend (fast, touch + keyboard):
- Customer search/quick-create by phone; garment quick-pick grid → service → qty; per-piece notes and
  damage photo; add-ons; express toggle; cart with tax breakdown; due date; delivery type.
- Payment dialog (methods, split, advance, credit, change).
- After save: 80 mm receipt, garment tags, A4 invoice PDF, "Send on WhatsApp" (wa.me link).
- Shortcuts F2 / F9 / Ctrl+P; barcode scanner input.
```

---

## Phase 8 — Laundry order lifecycle, board, delivery, notifications

```markdown
# Phase 8: Order lifecycle, orders board, delivery, notifications — BACKEND + FRONTEND
Read spec sections 5.10, 6.3, 6.4.

- Status flow per piece and order (Received → Processing → Ready → Out for delivery → Delivered;
  Cancelled with reason → reversal postings in Accounts).
- Scan tag to update status, bulk update, status timeline, rewash/complaint, overdue and unclaimed orders.
- Delivery/collection list, collect balance (PaymentReceived event), mark delivered.
- Notifications + SignalR push; bell with live count.
- Frontend: Kanban board + list with filters, order detail, scan station, mobile delivery page,
  one-click WhatsApp "order ready" message.
```

---

## Phase 9 — Shifts, day-end, dashboards, reports

```markdown
# Phase 9: Shifts, day-end closing, dashboards, reports — BACKEND + FRONTEND
Read spec sections 5.7, 5.11.

- Shifts: open with opening cash, cash in/out (posted to Accounts), close with counted cash and
  difference, manager approval; day-end report per branch.
- Laundry dashboard (today's orders, ready, overdue, revenue, pending payments) and laundry reports
  (sales, orders by status, staff performance) with head-office consolidated view; CSV/PDF export.
- Inventory & Accounts dashboard (sales vs purchases, cash/bank balances, receivables, payables,
  low stock).
```

---

## Phase 10 — Offline mode and PWA

```markdown
# Phase 10: Offline-first POS and PWA — BACKEND + FRONTEND
Read spec sections 3 (rules 7–8) and 5.14.

- PWA (vite-plugin-pwa), Dexie cache (price list, items, recent customers, open orders, settings),
  outbox with client UUIDs, temporary document numbers, sync engine (push/pull, retry, indicator,
  pending count, conflict list).
- POST /api/sync/push (idempotent, ordered, server recalculates, returns final ids/numbers) and
  GET /api/sync/pull?since=. Accounting postings happen on the server when synced actions are applied.
- Tests: duplicate push ignored, offline orders get final numbers, price changes recalculated.
```

---

## Phase 11 — Platform admin UI, hardening, demo data, launch prep

```markdown
# Phase 11: Platform admin UI, hardening, demo data, launch prep — BACKEND + FRONTEND
Read spec sections 4.5, 4.6, 9.

- Admin UI (/admin): companies, detail, suspend/reactivate, assign plan, stats.
- Plan limits in UI, trial expiry banner, read-only mode when expired.
- Security review, tenant isolation tests for every module, rate limits, CORS, uploads, receipt links.
- Performance indexes; full Arabic/RTL pass; 1366×768 pass; empty/loading/error states everywhere.
- Demo seed (India + GCC companies with 2 months of purchases, laundry orders and accounts).
- docs/USER_GUIDE.md and README update; list known gaps and next steps.
```

---

## After the MVP
Retail POS (supermarket checkout) → Restaurant + Waiter → Van Sales → Gym → CRM → Zoho CRM integration →
AI assistant → E-invoicing → Email verification + phone OTP → Online subscription payments → Hosting.
