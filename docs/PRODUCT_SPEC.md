# BusinessHub — Product Specification (v1)

> Working name: **BusinessHub** (final product name to be decided — replace everywhere when known).
> This file is the single source of truth for the build. Every build prompt refers to it.
> Place it at `docs/PRODUCT_SPEC.md` in the repository.

---

## 1. Product summary

A subscription-based, multi-tenant SaaS for small retailers and service shops in **India and the Gulf (GCC)**.
A business owner signs up, creates one or more **companies**, adds **branches** under each company, and
enables **applications** (modules) for each company. Every company always has **Inventory & Accounts**
enabled; other applications (Laundry, Restaurant, …) are enabled per company with "Set up".

- **MVP (target: 31 December 2026):** Inventory & Accounts (built first), then Laundry Management, plus the
  shared platform they need.
- **Later:** Retail POS (supermarket checkout), Restaurant POS, Waiter Ordering, Gym, Van Sales, CRM,
  integrations, AI assistant.
- **Scale target, year one:** up to ~1,000 companies, several branches each.

---

## 2. Tech stack (fixed)

| Area | Choice |
|---|---|
| Backend | .NET 10 (LTS), ASP.NET Core Minimal APIs, C# |
| Architecture | Modular monolith, clean layering inside modules |
| Database | PostgreSQL 17, EF Core 10 + Npgsql, migrations |
| Real-time | SignalR (`/hubs/live`) |
| Auth | JWT access token + refresh token; cashier PIN login |
| Frontend | React + TypeScript + Vite, Tailwind CSS, Framer Motion, React Router, TanStack Query |
| Offline | IndexedDB via Dexie, outbox queue, idempotent sync endpoint, installable PWA |
| i18n | English + Arabic (RTL) with react-i18next; backend resource files |
| Icons | lucide-react |
| Dev environment | Docker Compose for PostgreSQL |
| Tests | xUnit (+ Testcontainers for PostgreSQL integration tests) |

---

## 3. Architecture rules

1. **Modular monolith.** One API, one database. Code split into `SharedKernel`, `Infrastructure`, `Core/*`,
   `Modules/*`, `Integrations/*`.
2. **Dependency direction:** SharedKernel depends on nothing. Core never references Modules or Integrations.
   Modules may reference Core. Only `PosSaas.Api` references everything.
3. **Multi-tenancy:** shared database. Every company-owned row inherits `BaseEntity` with `TenantId`
   (= CompanyId). EF Core global query filters enforce isolation. Users are NOT tenant-scoped.
4. **Module contract:** each module implements `IModule` (`Key`, `AddServices`, `MapEndpoints`) and its endpoints
   are guarded by a "module is active for this company" filter.
5. **Transactional outbox** for anything sent outside the app (notifications, future integrations).
6. **Money:** always `decimal`; prices 2 decimals, costs 4 decimals. Currency per company.
7. **Server is the source of truth** for prices, tax and totals. Offline clients send intent; the server
   recalculates and stores the final values.
8. **Client-generated UUIDs** for offline-created records; sync endpoint is idempotent.
9. **Audit log** for sensitive actions (price changes, refunds, voids, cash differences, role changes).
10. **No business logic in controllers/endpoints** — endpoints call application handlers.

---

## 4. Accounts, companies, branches

### 4.1 Signup and onboarding flow
Figma file: `https://www.figma.com/design/fUa7nroReE7ItjlRC1diy1/Untitled` — frames
"Complete Your Account — Desktop/Mobile" (175:229 / 175:230), "Creating Account — Desktop/Mobile"
(175:233 / 175:234), "Account Created — Desktop/Mobile" (175:231 / 175:232),
"Create account button states" (175:257), "Application Launcher — New Account / Mobile" (175:562 / 175:763).

1. **Sign up** ("Complete Your Account" screen) — account/user information only, no company yet:
   - Business Name * (the account's display name; used in "Welcome, {Business Name}")
   - Email Address * (normal editable input for now — **no email verification in this version**; the
     "Email Verified" badge/locked state is hidden behind a feature flag for later)
   - Phone Number * with country code picker (India + 6 GCC countries; default guessed from browser
     locale/timezone, else India)
   - WhatsApp Number with "Same as phone number" checkbox (checked = field disabled and mirrors phone)
   - Password * with 3-segment strength bar and live checklist: at least 8 characters, one uppercase,
     one lowercase, one number, one special character
   - Confirm Password *
   - Referral Code (optional) with "Apply" — validates format only and is saved; no rewards yet
   - **Create Account** button states: default, hover, disabled (until the form is valid), loading
     ("Creating account..." with spinner), success ("Account Created" green).
   - Only **email** is unique across the platform.
2. On submit, a **"Setting up your account"** modal (spinner, "Creating account...") shows over the form —
   visible for at least ~1 second.
3. On success, an **"Account Created"** modal replaces it (green check, "Your account and business profile have
   been created successfully.", button **Continue to Dashboard →**). The user is already logged in.
4. **Continue to Dashboard** opens the **Application Launcher**. A new user has no company yet → empty state
   "Create your first company" with the **Create New Company** button; application cards are shown disabled
   until a company exists.
5. **Create New Company** (modal or page): company name *, country *, currency * (auto from country,
   editable), timezone * (auto from country), industry (optional, for reports only), tax registration
   number (GSTIN/TRN, optional), address (optional).
   - A first branch is created automatically and marked **Head office**.
   - **Inventory & Accounts** (`inventory-accounts`) is enabled automatically — for every company, always on,
     cannot be disabled (card shows "Active · Included").
   - A **14-day trial** subscription starts for the company.
   - The new company becomes the selected company in the launcher.
6. Other applications are enabled per company from the launcher with **Set up**.
7. The same user can create more companies and add more branches to each company.

### 4.2 Entities
- **User** — Id, BusinessName (account display name), Email (unique), PhoneCountryCode, Phone,
  WhatsAppCountryCode, WhatsAppNumber, PasswordHash, ReferralCode (optional), PreferredLanguage,
  IsPlatformAdmin, EmailVerified (false for now), Status, CreatedAt.
- **Company** — Id, Name, Code (unique, auto-generated from name, e.g. `FMT-001`), Industry (optional),
  Country, Currency, Timezone, TaxRegistrationNo, TaxMode (auto from country: India → IndiaGST,
  GCC → GCCVAT), Address, LogoUrl, DefaultLanguage, Status, CreatedByUserId.
- **Branch** — Id, CompanyId, Name, Code, Address, Phone, IsHeadOffice, Status.
- **UserCompanyMembership** — UserId, CompanyId, RoleId, IsActive, AllBranches (bool), JoinedAt.
- **UserBranchAccess** — MembershipId, BranchId (used when AllBranches = false).
- **Role** — company-scoped, with **RolePermission** list. System roles seeded per company.
- **CompanyModule** — CompanyId, ModuleKey, Status (NotEnabled / Active / Disabled), EnabledAt.

### 4.3 Roles (system roles, editable permissions)
| Role | Summary |
|---|---|
| Owner | Everything, including billing/subscription, users, all branches, delete company |
| Manager | Operations for assigned branches: orders, customers, prices, reports, shifts, staff (not owner settings) |
| Cashier | Create/collect orders, payments, open/close own shift, view own sales |
| Waiter | (Restaurant, later) take table orders |
| Staff | Laundry workers: update order/garment status, no prices or payments |

**Head office:** users with AllBranches access (Owner, head-office Manager) see consolidated data across
branches and can set company-wide prices; branch users see only their branches.

Permissions are strings like `laundry.order.create`, `laundry.order.update_status`, `orders.refund`,
`settings.tax.manage`, `users.manage`, `reports.view_all_branches`.

### 4.4 Login
- **Admin/back-office:** email + password → JWT (15 min) + refresh token (rotating, 30 days).
- **POS quick login:** on a device already signed in to a branch, staff switch user with a **4-digit PIN**
  (PIN hashed, set per membership, lockout after 5 wrong attempts).
- **Company selection:** `POST /api/auth/select-company` issues a token with `company_id` (+ allowed branches).
- Phone OTP login: **later** (needs an SMS provider).

### 4.5 Platform super-admin (basic, MVP)
For the SaaS owner. Separate area `/admin`, only `IsPlatformAdmin` users.
- List/search companies, view status, branches, users count, modules, plan.
- Suspend / reactivate a company.
- Assign plan and subscription dates manually.
- View basic platform stats (companies, active users, orders today).

### 4.6 Plans (structure now, payments later)
- **Plan** — Name, MaxBranches, MaxUsers, AllowedModuleKeys, MonthlyPrice per currency.
- **CompanySubscription** — CompanyId, PlanId, Status (Trial / Active / PastDue / Cancelled), StartsAt, EndsAt.
- New companies start on a **14-day trial**. Limits are enforced (branches, users, modules).
- Online subscription payment (Razorpay/Stripe) is **later**; super-admin activates plans manually for now.

---

## 5. Shared platform features (Core)

### 5.1 Company settings
Business profile, logo, address, tax settings, invoice/receipt settings, numbering, languages,
working hours, default due-date rules (laundry).

### 5.2 Tax engine (India + GCC, configurable per company)
- **TaxMode:** `IndiaGST` or `GCCVAT` (or `None`).
- **India GST:** tax rates per item/service (0, 5, 12, 18, 28 %), HSN/SAC code on items/services,
  intra-state → CGST + SGST (split equally), inter-state → IGST (based on company state vs customer state;
  default intra-state for walk-in customers). Company GSTIN, customer GSTIN optional (B2B).
- **GCC VAT:** single rate per country (configurable, e.g. 5 % UAE/Qatar-ready, 15 % Saudi), TRN on invoice.
- **Price entry:** per company setting — prices **inclusive** or **exclusive** of tax.
- Rounding: line-level tax rounded to 2 decimals; bill-level rounding to nearest 0.01 (option for
  cash rounding to nearest 1 / 0.25 later).
- Tax summary on receipts (breakdown per rate).
- **E-invoicing (India IRN, Saudi ZATCA)**: later — keep invoice data structured so it can be added.

### 5.3 Document numbering
Per branch, per document type, per financial year: e.g. `LD-BR1-2627-000123`. Configurable prefix.
Offline-created documents get a temporary number on the device and a final number on sync
(receipts show the temporary number + a QR/lookup code until synced; final number shown on reprint).

### 5.4 Customers (core, used by all modules)
Name, phone (primary key for search, unique per company), alternate phone, email, address(es),
customer GSTIN/TRN (optional), notes, tags, preferred language.
- **Credit balance (khata):** customers can have an outstanding balance; credit limit optional.
  Ledger of charges and payments; payment against outstanding balance.
- Purchase/order history across modules.
- Loyalty points: **later**.

### 5.5 Payments (manual recording)
Methods (configurable list): Cash, Card, UPI, Bank transfer, Wallet, Credit (on account).
- Split payments across methods.
- Partial payment / advance at order intake; balance at delivery.
- Card/UPI reference number field (optional).
- Change calculation for cash.
- No payment gateway in MVP.

### 5.6 Discounts
- Line discount (amount or %), bill discount (amount or %).
- Permission-controlled max discount % per role.
- Coupons / offers / happy hours: **later**.

### 5.7 Shifts and day-end closing
- Cashier opens a shift with opening cash.
- Cash in / cash out entries (e.g. petty expenses) with reason.
- Close shift: system expected cash vs counted cash → difference recorded; manager can approve.
- **Day-end report** per branch: sales by method, refunds, discounts, tax, cash difference, orders created/delivered.

### 5.8 Receipts and printing
- **80 mm thermal** receipt (browser print with a print-optimised layout; ESC/POS direct printing later).
- **A4 invoice PDF** (tax invoice format for India/GCC).
- **WhatsApp share**: generate a public, unguessable receipt link (`/r/{token}`) and open
  `wa.me/<phone>?text=...` with the link — no WhatsApp API needed.
- Bilingual receipts (English + Arabic) when the company language is Arabic.
- Garment **tag labels** printable on thermal printer (laundry).

### 5.9 Hardware (MVP)
- Barcode/QR scanner (keyboard-wedge — scans into focused input) for order lookup by tag/receipt code.
- Thermal receipt printer via the browser print dialog.

### 5.10 Notifications
In-app notifications (bell + unread count) delivered via SignalR, e.g. "Order LD-…-123 is ready",
"Shift closed with difference". Customer messages via WhatsApp share links only (no SMS/API in MVP).

### 5.11 Reports and dashboard (MVP)
- Company dashboard / Application Launcher (company selector, module cards).
- Laundry dashboard: today's orders, ready for pickup, overdue, revenue today, pending payments.
- Reports: sales summary (by day/branch/method), tax report (GST: CGST/SGST/IGST by rate; VAT summary),
  orders by status, customer outstanding balances, staff/cashier performance, day-end report.
- Export CSV and PDF.

### 5.12 Inventory & Accounts module (`inventory-accounts`) — always enabled, built FIRST
Renamed from "Supermarket POS". Card: "Inventory & Accounts — Products, stock, purchases and accounting".
Enabled automatically for every company and cannot be disabled. Other apps (Laundry, Retail POS,
Restaurant, Van Sales…) use it for products, stock and accounting.

**Inventory**
- Products/items: name (en/ar), SKU, barcode(s), category, brand, unit of measure + alternate units with
  conversion, item type (Stock item / Service / Non-stock), purchase price, selling price, tax rate,
  HSN/SAC, reorder level, image, active.
- Stock per branch: append-only `StockTransactions` ledger + `ItemStock` snapshot (qty, avg cost, value).
- Valuation: **weighted average cost** (FIFO/batch/expiry later). Cost stored on every outgoing line.
- Suppliers master (contact, tax no., opening balance, payment terms).
- Purchases: purchase orders (optional), purchase invoices (posting increases stock and supplier balance),
  purchase returns, duplicate supplier-invoice check, attach documents.
- Stock transfers between branches (at cost), stock adjustments (damage, expiry, count corrections) with
  reason, opening stock.
- **Negative stock allowed with a warning.**
- Reports: stock on hand, stock valuation, stock movement, low stock / reorder, purchase register.

**Accounts**
- Chart of accounts (seeded per country template: India / GCC) with groups: Assets, Liabilities, Equity,
  Income, Expenses; editable sub-accounts.
- Double-entry journal: every posting creates balanced journal entries (debit = credit), never edited —
  reversed with a new entry.
- **Automatic postings** from other modules: sales/invoices (income + tax payable + receivable or cash),
  payments received, purchases (inventory/expense + tax receivable + payable), supplier payments,
  stock adjustments, cost of goods sold, cash in/out from shifts.
- Manual journal entries (permission), expenses with categories, cash and bank accounts, payments
  to suppliers, receipts from customers, contra (cash ↔ bank).
- Customer and supplier ledgers and outstanding balances (receivables / payables, ageing).
- Financial year per company; period lock (no postings before a locked date).
- Reports: day book, ledger, trial balance, profit & loss, balance sheet, cash book/bank book,
  tax reports (GST / VAT), receivables & payables ageing. Export CSV/PDF.
- Laundry (and every future sales module) posts its sales, payments and expenses here automatically.

### 5.13 Localization
English and Arabic, full RTL layout support, numbers/dates via `Intl` with company timezone.
Backend validation/error messages localized. All UI strings in translation files from the start.

### 5.14 Offline and PWA
- Installable PWA. App shell and static assets cached.
- **Works offline for several hours:** create laundry orders, take payments, update statuses, look up
  recently used customers and the price list.
- Data cached locally: price list, services, garment types, recent customers (e.g. last 2,000), open orders
  for the branch.
- Every offline action is written to an IndexedDB **outbox** with a client UUID; `POST /api/sync/push`
  applies them idempotently in order; `GET /api/sync/pull?since=` returns changes.
- Clear online/offline indicator and "pending sync" count. Conflicts: server wins on prices/totals;
  status changes apply in timestamp order; conflicts are listed for a manager.

---

## 6. MVP module: Laundry Management (`laundry`) — built after Inventory & Accounts
Laundry services are items of type *Service* in Inventory & Accounts; laundry orders post sales, tax and
payments to Accounts automatically.

### 6.1 Price list (per piece)
- **Garment types** (e.g. Shirt, Trousers, Saree, Kandura/Thobe, Abaya, Bedsheet, Blanket, Suit 2-pc).
- **Service types** (e.g. Wash & Iron, Dry Clean, Iron/Press only, Wash & Fold, Stain removal).
- **Price matrix:** garment × service → price (+ tax rate, SAC/HSN code). Company-wide default with
  optional branch override.
- **Express/urgent** option: surcharge % or fixed, shorter due time.
- **Add-ons** per piece (e.g. starch, hanger, fragrance) with a price.
- Garment images/icons optional; quick-pick grid on the POS screen.

### 6.2 Order intake (laundry POS screen)
- Find or quick-create customer by phone.
- Add pieces: tap garment → choose service → quantity; per-piece notes (color, brand, stain, damage),
  optional photo of damage.
- Express toggle; pickup date/time (auto from rules, editable).
- Discounts, tax, total, advance/partial or full payment, or credit.
- Save → order number + **tag numbers per piece** (e.g. `123-1/5 … 123-5/5`) → print receipt + tags →
  optional WhatsApp share.
- Delivery type: **Walk-in pickup** or **Home delivery** (address, delivery charge, assigned staff).
- Pickup from customer (collection) can be recorded as an order with "To be collected" status.

### 6.3 Order lifecycle
`Received → Processing (Washing / Dry cleaning / Ironing) → Ready → Out for delivery → Delivered`
plus `Cancelled` (with reason, permission-controlled).
- Status per **order** and per **piece** (an order is Ready when all pieces are ready).
- Staff update status by scanning the tag or receipt code.
- On **Ready**: in-app notification + one-click WhatsApp message to the customer ("Your order … is ready,
  balance …").
- Overdue highlighting when past due date.
- Delivery/collection: pay balance, mark delivered, record who collected.
- Rewash/complaint: reopen pieces with a reason (no charge).
- Unclaimed orders report (ready but not collected after N days).

### 6.4 Laundry screens
- POS / New order (fast, keyboard and touch friendly, works offline).
- Orders board (Kanban by status) and list with filters (branch, status, due date, customer, overdue).
- Order detail (pieces, tags, timeline/history, payments, reprint, share).
- Delivery list for drivers/staff (today's deliveries and collections).
- Price list management (garments, services, matrix, add-ons, express rules).
- Laundry dashboard and reports.

### 6.5 Laundry permissions (examples)
`laundry.order.create`, `laundry.order.update_status`, `laundry.order.cancel`, `laundry.order.discount`,
`laundry.pricelist.manage`, `laundry.delivery.manage`, `laundry.reports.view`.

---

## 7. Later phases (not in MVP — keep architecture ready)

| Phase | Scope |
|---|---|
| Retail POS | Supermarket/retail checkout counter (barcode billing, held bills, weighing-scale barcodes) built on Inventory & Accounts |
| Restaurant POS + Waiter app | Tables, KOT, kitchen display/printer, split bills, dine-in/takeaway/delivery; waiter app requires Restaurant |
| Gym | Members, plans, attendance, renewals |
| Van Sales | Routes, van stock, collections, mobile app |
| CRM | Leads, pipelines, follow-ups on top of core Customers |
| Integrations | Zoho CRM first, then Zoho Books / Tally, WhatsApp Business API, SMS (via outbox + adapters) |
| AI assistant (phase 2) | Tool calling: draft invoice/order, find customer, today's sales, low stock; human confirms; small model; usage limits per plan |
| E-invoicing | India GST IRN, Saudi ZATCA |
| SaaS billing | Online subscription payments (Razorpay for India, Stripe/regional for GCC) |
| Hosting/deployment | Decided after the apps are built |

---

## 8. UI and design

- Design reference: **Application Launcher** screenshot (white cards, very light grey page, blue primary).
- Compact scale: body 13 px, descriptions 12 px, labels 11 px, card titles 15 px, buttons 36 px tall,
  top bar 56 px, card radius 12 px, button radius 8 px, grid gap 16 px. Test at 1366×768.
- Colors: page `#F7F8FA`, card `#FFFFFF`, border `#E5E7EB`, text `#111827`, muted `#6B7280`,
  primary `#2563EB`, success `#047857` on `#ECFDF5`, danger `#EF4444`.
- Framer Motion: subtle fade/slide and hover lift only; respect `prefers-reduced-motion`.
- Use logical Tailwind classes (`ms-`, `me-`, `ps-`, `pe-`, `start-`, `end-`) everywhere for RTL.
- POS screens are touch-friendly (min 44 px tap targets) and keyboard-friendly (shortcuts for search, pay, print).

---

## 9. Non-functional requirements

- Isolation: no request may read or write another company's data (tested).
- Performance: POS actions < 300 ms on the server; order search < 500 ms with 100k orders per company.
- Indexes on TenantId + common filters (status, branch, created date, customer phone).
- Security: hashed passwords (ASP.NET Core Identity hasher), rate-limited login, refresh token rotation,
  HTTPS, CORS locked to frontend origin, secrets from configuration/user-secrets (never committed).
- Soft delete for master data; orders/payments are never hard-deleted (cancel/void with reason).
- Structured logging (Serilog), health endpoint, global exception handler with problem details.
- Every module ships with unit tests for its rules and at least one integration test per main endpoint.
