# BusinessHub (pos-saas): working rules for Claude Code

You are building BusinessHub, a multi-tenant SaaS (ASP.NET Core .NET 10 modular monolith + PostgreSQL +
React/TypeScript/Vite/Tailwind). The full product spec is in docs/PRODUCT_SPEC.md (v2): read the sections
named in the current phase (docs/BUILD_PROMPTS.md) before writing code, and follow its architecture rules
(section 3) strictly.

## Session rules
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

## Project notes
- Decisions the spec does not settle go in docs/DECISIONS.md (D-NNN); each phase adds a section to docs/GAP_REPORT.md.
- Secrets come from configuration or user-secrets and are never committed. The passwords in
  appsettings.Development.json are local placeholders (README lists the seed accounts).
- Integration tests use Testcontainers (Docker must be running). Frontend lint: `npx oxlint src`.
- Figma: file `fUa7nroReE7ItjlRC1diy1`; node ids per screen are listed in docs/BUILD_PROMPTS.md.
