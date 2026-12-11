using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PosSaas.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Phase5MergeAccountingTaxesVoucherSeries : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "accounting");

            migrationBuilder.EnsureSchema(
                name: "taxes");

            migrationBuilder.AddColumn<string>(
                name: "AddressLine1",
                schema: "tenancy",
                table: "companies",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AddressLine2",
                schema: "tenancy",
                table: "companies",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BaseCurrency",
                schema: "tenancy",
                table: "companies",
                type: "character varying(3)",
                maxLength: 3,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "City",
                schema: "tenancy",
                table: "companies",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ContactPerson",
                schema: "tenancy",
                table: "companies",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CountryCode",
                schema: "tenancy",
                table: "companies",
                type: "character varying(2)",
                maxLength: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "DefaultTaxRate",
                schema: "tenancy",
                table: "companies",
                type: "numeric",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EmailAddress",
                schema: "tenancy",
                table: "companies",
                type: "character varying(320)",
                maxLength: 320,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MobileNumber",
                schema: "tenancy",
                table: "companies",
                type: "character varying(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PostalCode",
                schema: "tenancy",
                table: "companies",
                type: "character varying(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "StateRegion",
                schema: "tenancy",
                table: "companies",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "TaxInclusivePricing",
                schema: "tenancy",
                table: "companies",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "TaxRegistrationNumber",
                schema: "tenancy",
                table: "companies",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TaxType",
                schema: "tenancy",
                table: "companies",
                type: "character varying(16)",
                maxLength: 16,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Website",
                schema: "tenancy",
                table: "companies",
                type: "character varying(2048)",
                maxLength: 2048,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "WhatsAppNumber",
                schema: "tenancy",
                table: "companies",
                type: "character varying(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "account_groups",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Name = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    NormalizedName = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    ParentGroupId = table.Column<Guid>(type: "uuid", nullable: true),
                    Classification = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    AllowsPosting = table.Column<bool>(type: "boolean", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    IsSystemRequired = table.Column<bool>(type: "boolean", nullable: false),
                    UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    CodePrefix = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    NextLedgerNumber = table.Column<long>(type: "bigint", nullable: false),
                    LedgerNumberStep = table.Column<long>(type: "bigint", nullable: false),
                    LedgerNumberWidth = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_account_groups", x => x.Id);
                    table.CheckConstraint("CK_account_groups_numbering", "\"LedgerNumberStep\" > 0 AND \"LedgerNumberWidth\" BETWEEN 1 AND 12 AND \"NextLedgerNumber\" >= 0");
                    table.ForeignKey(
                        name: "FK_account_groups_account_groups_ParentGroupId",
                        column: x => x.ParentGroupId,
                        principalSchema: "accounting",
                        principalTable: "account_groups",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_account_groups_companies_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "tenancy",
                        principalTable: "companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "financial_years",
                schema: "tenancy",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    IsDefault = table.Column<bool>(type: "boolean", nullable: false),
                    IsClosed = table.Column<bool>(type: "boolean", nullable: false),
                    UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_financial_years", x => x.Id);
                    table.CheckConstraint("CK_financial_years_date_range", "\"EndDate\" >= \"StartDate\"");
                    table.CheckConstraint("CK_financial_years_default_active", "NOT \"IsDefault\" OR (\"IsActive\" AND NOT \"IsClosed\")");
                    table.ForeignKey(
                        name: "FK_financial_years_companies_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "tenancy",
                        principalTable: "companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "inventory_settings",
                schema: "inventory",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SettingsJson = table.Column<string>(type: "jsonb", nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_inventory_settings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_inventory_settings_companies_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "tenancy",
                        principalTable: "companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "inventory_settings_audit",
                schema: "inventory",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    Action = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    ChangedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    BeforeJson = table.Column<string>(type: "jsonb", nullable: true),
                    AfterJson = table.Column<string>(type: "jsonb", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_inventory_settings_audit", x => x.Id);
                    table.ForeignKey(
                        name: "FK_inventory_settings_audit_companies_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "tenancy",
                        principalTable: "companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "tax_categories",
                schema: "taxes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Name = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    Description = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tax_categories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_tax_categories_companies_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "tenancy",
                        principalTable: "companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "tax_masters",
                schema: "taxes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Name = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    CountryCode = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: false),
                    Type = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tax_masters", x => x.Id);
                    table.ForeignKey(
                        name: "FK_tax_masters_companies_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "tenancy",
                        principalTable: "companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "thermal_templates",
                schema: "orders",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    TemplateType = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    PaperWidthMm = table.Column<int>(type: "integer", nullable: false),
                    LayoutJson = table.Column<string>(type: "jsonb", nullable: false),
                    Version = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    IsDefault = table.Column<bool>(type: "boolean", nullable: false),
                    Status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_thermal_templates", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "account_group_audits",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountGroupId = table.Column<Guid>(type: "uuid", nullable: false),
                    Action = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    ChangedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    BeforeJson = table.Column<string>(type: "jsonb", nullable: true),
                    AfterJson = table.Column<string>(type: "jsonb", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_account_group_audits", x => x.Id);
                    table.ForeignKey(
                        name: "FK_account_group_audits_account_groups_AccountGroupId",
                        column: x => x.AccountGroupId,
                        principalSchema: "accounting",
                        principalTable: "account_groups",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_account_group_audits_companies_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "tenancy",
                        principalTable: "companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ledger_accounts",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountGroupId = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    NormalizedName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    IsSystemRequired = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ledger_accounts", x => x.Id);
                    table.UniqueConstraint("AK_ledger_accounts_Id_TenantId", x => new { x.Id, x.TenantId });
                    table.ForeignKey(
                        name: "FK_ledger_accounts_account_groups_AccountGroupId",
                        column: x => x.AccountGroupId,
                        principalSchema: "accounting",
                        principalTable: "account_groups",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ledger_accounts_companies_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "tenancy",
                        principalTable: "companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "journal_entries",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Number = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    EntryDate = table.Column<DateOnly>(type: "date", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: false),
                    FinancialYearId = table.Column<Guid>(type: "uuid", nullable: false),
                    Description = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    SourceModule = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    SourceReference = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    Status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    PostedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ReversalOfEntryId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_journal_entries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_journal_entries_branches_BranchId",
                        column: x => x.BranchId,
                        principalSchema: "tenancy",
                        principalTable: "branches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_journal_entries_companies_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "tenancy",
                        principalTable: "companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_journal_entries_financial_years_FinancialYearId",
                        column: x => x.FinancialYearId,
                        principalSchema: "tenancy",
                        principalTable: "financial_years",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_journal_entries_journal_entries_ReversalOfEntryId",
                        column: x => x.ReversalOfEntryId,
                        principalSchema: "accounting",
                        principalTable: "journal_entries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "voucher_series",
                schema: "tenancy",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: false),
                    FinancialYearId = table.Column<Guid>(type: "uuid", nullable: false),
                    VoucherType = table.Column<string>(type: "character varying(48)", maxLength: 48, nullable: false),
                    SeriesName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Prefix = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    Suffix = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: true),
                    StartingNumber = table.Column<long>(type: "bigint", nullable: false),
                    CurrentNumber = table.Column<long>(type: "bigint", nullable: false),
                    NumberLength = table.Column<int>(type: "integer", nullable: false),
                    IsDefault = table.Column<bool>(type: "boolean", nullable: false),
                    AutoGenerateNumber = table.Column<bool>(type: "boolean", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_voucher_series", x => x.Id);
                    table.ForeignKey(
                        name: "FK_voucher_series_branches_BranchId",
                        column: x => x.BranchId,
                        principalSchema: "tenancy",
                        principalTable: "branches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_voucher_series_financial_years_FinancialYearId",
                        column: x => x.FinancialYearId,
                        principalSchema: "tenancy",
                        principalTable: "financial_years",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "tax_category_mappings",
                schema: "taxes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TaxMasterId = table.Column<Guid>(type: "uuid", nullable: false),
                    TaxCategoryId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tax_category_mappings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_tax_category_mappings_companies_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "tenancy",
                        principalTable: "companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_tax_category_mappings_tax_categories_TaxCategoryId",
                        column: x => x.TaxCategoryId,
                        principalSchema: "taxes",
                        principalTable: "tax_categories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_tax_category_mappings_tax_masters_TaxMasterId",
                        column: x => x.TaxMasterId,
                        principalSchema: "taxes",
                        principalTable: "tax_masters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "tax_rate_versions",
                schema: "taxes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TaxMasterId = table.Column<Guid>(type: "uuid", nullable: false),
                    Rate = table.Column<decimal>(type: "numeric(9,4)", precision: 9, scale: 4, nullable: false),
                    EffectiveFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    EffectiveTo = table.Column<DateOnly>(type: "date", nullable: true),
                    IsInclusive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tax_rate_versions", x => x.Id);
                    table.CheckConstraint("CK_tax_rate_versions_range", "\"EffectiveTo\" IS NULL OR \"EffectiveTo\" >= \"EffectiveFrom\"");
                    table.ForeignKey(
                        name: "FK_tax_rate_versions_companies_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "tenancy",
                        principalTable: "companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_tax_rate_versions_tax_masters_TaxMasterId",
                        column: x => x.TaxMasterId,
                        principalSchema: "taxes",
                        principalTable: "tax_masters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ledger_account_audits",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LedgerAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    Action = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    ChangedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    BeforeJson = table.Column<string>(type: "jsonb", nullable: true),
                    AfterJson = table.Column<string>(type: "jsonb", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ledger_account_audits", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ledger_account_audits_companies_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "tenancy",
                        principalTable: "companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ledger_account_audits_ledger_accounts_LedgerAccountId",
                        column: x => x.LedgerAccountId,
                        principalSchema: "accounting",
                        principalTable: "ledger_accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "journal_lines",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    JournalEntryId = table.Column<Guid>(type: "uuid", nullable: false),
                    LineNumber = table.Column<int>(type: "integer", nullable: false),
                    LedgerAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    Description = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    Debit = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    Credit = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_journal_lines", x => x.Id);
                    table.CheckConstraint("CK_journal_lines_one_sided_amount", "\"Debit\" >= 0 AND \"Credit\" >= 0 AND ((\"Debit\" = 0 AND \"Credit\" > 0) OR (\"Credit\" = 0 AND \"Debit\" > 0))");
                    table.ForeignKey(
                        name: "FK_journal_lines_companies_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "tenancy",
                        principalTable: "companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_journal_lines_journal_entries_JournalEntryId",
                        column: x => x.JournalEntryId,
                        principalSchema: "accounting",
                        principalTable: "journal_entries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_journal_lines_ledger_accounts_LedgerAccountId",
                        column: x => x.LedgerAccountId,
                        principalSchema: "accounting",
                        principalTable: "ledger_accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "voucher_number_reservations",
                schema: "tenancy",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    VoucherSeriesId = table.Column<Guid>(type: "uuid", nullable: false),
                    FinancialYearId = table.Column<Guid>(type: "uuid", nullable: false),
                    VoucherType = table.Column<string>(type: "character varying(48)", maxLength: 48, nullable: false),
                    DocumentNumber = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    SequenceNumber = table.Column<long>(type: "bigint", nullable: false),
                    DocumentId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_voucher_number_reservations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_voucher_number_reservations_financial_years_FinancialYearId",
                        column: x => x.FinancialYearId,
                        principalSchema: "tenancy",
                        principalTable: "financial_years",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_voucher_number_reservations_voucher_series_VoucherSeriesId",
                        column: x => x.VoucherSeriesId,
                        principalSchema: "tenancy",
                        principalTable: "voucher_series",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "tax_calculation_rows",
                schema: "taxes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TaxRateVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    RowNumber = table.Column<int>(type: "integer", nullable: false),
                    ComponentName = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Type = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    LedgerAccountId = table.Column<Guid>(type: "uuid", nullable: true),
                    AccountCode = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    Percentage = table.Column<decimal>(type: "numeric(9,4)", precision: 9, scale: 4, nullable: false),
                    CalculationBase = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tax_calculation_rows", x => x.Id);
                    table.CheckConstraint("CK_tax_calculation_rows_row_number", "\"RowNumber\" > 0");
                    table.ForeignKey(
                        name: "FK_tax_calculation_rows_companies_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "tenancy",
                        principalTable: "companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_tax_calculation_rows_ledger_accounts_LedgerAccountId_Tenant~",
                        columns: x => new { x.LedgerAccountId, x.TenantId },
                        principalSchema: "accounting",
                        principalTable: "ledger_accounts",
                        principalColumns: new[] { "Id", "TenantId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_tax_calculation_rows_tax_rate_versions_TaxRateVersionId",
                        column: x => x.TaxRateVersionId,
                        principalSchema: "taxes",
                        principalTable: "tax_rate_versions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_account_group_audits_AccountGroupId",
                schema: "accounting",
                table: "account_group_audits",
                column: "AccountGroupId");

            migrationBuilder.CreateIndex(
                name: "IX_account_group_audits_history",
                schema: "accounting",
                table: "account_group_audits",
                columns: new[] { "TenantId", "AccountGroupId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_account_group_audits_TenantId",
                schema: "accounting",
                table: "account_group_audits",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_account_groups_company_code",
                schema: "accounting",
                table: "account_groups",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_account_groups_company_parent",
                schema: "accounting",
                table: "account_groups",
                columns: new[] { "TenantId", "ParentGroupId", "Name" });

            migrationBuilder.CreateIndex(
                name: "IX_account_groups_company_parent_name",
                schema: "accounting",
                table: "account_groups",
                columns: new[] { "TenantId", "ParentGroupId", "NormalizedName" },
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_account_groups_ParentGroupId",
                schema: "accounting",
                table: "account_groups",
                column: "ParentGroupId");

            migrationBuilder.CreateIndex(
                name: "IX_account_groups_TenantId",
                schema: "accounting",
                table: "account_groups",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_financial_years_single_default",
                schema: "tenancy",
                table: "financial_years",
                column: "TenantId",
                unique: true,
                filter: "\"IsDefault\" = true AND \"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_financial_years_tenant_dates",
                schema: "tenancy",
                table: "financial_years",
                columns: new[] { "TenantId", "StartDate", "EndDate" },
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_inventory_company_settings_company",
                schema: "inventory",
                table: "inventory_settings",
                column: "TenantId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_inventory_company_settings_audit_revision",
                schema: "inventory",
                table: "inventory_settings_audit",
                columns: new[] { "TenantId", "Revision" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_inventory_settings_audit_TenantId",
                schema: "inventory",
                table: "inventory_settings_audit",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_journal_entries_BranchId",
                schema: "accounting",
                table: "journal_entries",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_journal_entries_date_status",
                schema: "accounting",
                table: "journal_entries",
                columns: new[] { "TenantId", "EntryDate", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_journal_entries_FinancialYearId",
                schema: "accounting",
                table: "journal_entries",
                column: "FinancialYearId");

            migrationBuilder.CreateIndex(
                name: "IX_journal_entries_one_reversal",
                schema: "accounting",
                table: "journal_entries",
                columns: new[] { "TenantId", "ReversalOfEntryId" },
                unique: true,
                filter: "\"ReversalOfEntryId\" IS NOT NULL AND \"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_journal_entries_ReversalOfEntryId",
                schema: "accounting",
                table: "journal_entries",
                column: "ReversalOfEntryId");

            migrationBuilder.CreateIndex(
                name: "IX_journal_entries_TenantId",
                schema: "accounting",
                table: "journal_entries",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_journal_entries_voucher_number",
                schema: "accounting",
                table: "journal_entries",
                columns: new[] { "TenantId", "BranchId", "FinancialYearId", "Number" },
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_journal_lines_entry_order",
                schema: "accounting",
                table: "journal_lines",
                columns: new[] { "TenantId", "JournalEntryId", "LineNumber" },
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_journal_lines_JournalEntryId",
                schema: "accounting",
                table: "journal_lines",
                column: "JournalEntryId");

            migrationBuilder.CreateIndex(
                name: "IX_journal_lines_ledger",
                schema: "accounting",
                table: "journal_lines",
                columns: new[] { "TenantId", "LedgerAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_journal_lines_LedgerAccountId",
                schema: "accounting",
                table: "journal_lines",
                column: "LedgerAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_journal_lines_TenantId",
                schema: "accounting",
                table: "journal_lines",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_ledger_account_audits_history",
                schema: "accounting",
                table: "ledger_account_audits",
                columns: new[] { "TenantId", "LedgerAccountId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ledger_account_audits_LedgerAccountId",
                schema: "accounting",
                table: "ledger_account_audits",
                column: "LedgerAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_ledger_account_audits_TenantId",
                schema: "accounting",
                table: "ledger_account_audits",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_ledger_accounts_AccountGroupId",
                schema: "accounting",
                table: "ledger_accounts",
                column: "AccountGroupId");

            migrationBuilder.CreateIndex(
                name: "IX_ledger_accounts_company_code",
                schema: "accounting",
                table: "ledger_accounts",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_ledger_accounts_company_name",
                schema: "accounting",
                table: "ledger_accounts",
                columns: new[] { "TenantId", "NormalizedName" },
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_ledger_accounts_group_status",
                schema: "accounting",
                table: "ledger_accounts",
                columns: new[] { "TenantId", "AccountGroupId", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_ledger_accounts_TenantId",
                schema: "accounting",
                table: "ledger_accounts",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_tax_calculation_rows_LedgerAccountId_TenantId",
                schema: "taxes",
                table: "tax_calculation_rows",
                columns: new[] { "LedgerAccountId", "TenantId" });

            migrationBuilder.CreateIndex(
                name: "IX_tax_calculation_rows_TaxRateVersionId",
                schema: "taxes",
                table: "tax_calculation_rows",
                column: "TaxRateVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_tax_calculation_rows_TenantId",
                schema: "taxes",
                table: "tax_calculation_rows",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_tax_calculation_rows_version_row",
                schema: "taxes",
                table: "tax_calculation_rows",
                columns: new[] { "TenantId", "TaxRateVersionId", "RowNumber" },
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_tax_categories_tenant_code",
                schema: "taxes",
                table: "tax_categories",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_tax_categories_TenantId",
                schema: "taxes",
                table: "tax_categories",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_tax_category_mappings_TaxCategoryId",
                schema: "taxes",
                table: "tax_category_mappings",
                column: "TaxCategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_tax_category_mappings_TaxMasterId",
                schema: "taxes",
                table: "tax_category_mappings",
                column: "TaxMasterId");

            migrationBuilder.CreateIndex(
                name: "IX_tax_category_mappings_TenantId",
                schema: "taxes",
                table: "tax_category_mappings",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_tax_category_mappings_unique",
                schema: "taxes",
                table: "tax_category_mappings",
                columns: new[] { "TenantId", "TaxMasterId", "TaxCategoryId" },
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_tax_masters_tenant_country_code",
                schema: "taxes",
                table: "tax_masters",
                columns: new[] { "TenantId", "CountryCode", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_tax_masters_TenantId",
                schema: "taxes",
                table: "tax_masters",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_tax_rate_versions_tax_start",
                schema: "taxes",
                table: "tax_rate_versions",
                columns: new[] { "TenantId", "TaxMasterId", "EffectiveFrom" },
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_tax_rate_versions_TaxMasterId",
                schema: "taxes",
                table: "tax_rate_versions",
                column: "TaxMasterId");

            migrationBuilder.CreateIndex(
                name: "IX_tax_rate_versions_TenantId",
                schema: "taxes",
                table: "tax_rate_versions",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_thermal_templates_TenantId",
                schema: "orders",
                table: "thermal_templates",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_thermal_templates_TenantId_Name",
                schema: "orders",
                table: "thermal_templates",
                columns: new[] { "TenantId", "Name" });

            migrationBuilder.CreateIndex(
                name: "IX_thermal_templates_TenantId_TemplateType",
                schema: "orders",
                table: "thermal_templates",
                columns: new[] { "TenantId", "TemplateType" });

            migrationBuilder.CreateIndex(
                name: "IX_voucher_number_reservations_FinancialYearId",
                schema: "tenancy",
                table: "voucher_number_reservations",
                column: "FinancialYearId");

            migrationBuilder.CreateIndex(
                name: "IX_voucher_number_reservations_TenantId",
                schema: "tenancy",
                table: "voucher_number_reservations",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_voucher_number_reservations_unique_document_number",
                schema: "tenancy",
                table: "voucher_number_reservations",
                columns: new[] { "TenantId", "FinancialYearId", "DocumentNumber" },
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_voucher_number_reservations_VoucherSeriesId",
                schema: "tenancy",
                table: "voucher_number_reservations",
                column: "VoucherSeriesId");

            migrationBuilder.CreateIndex(
                name: "IX_voucher_series_BranchId",
                schema: "tenancy",
                table: "voucher_series",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_voucher_series_FinancialYearId",
                schema: "tenancy",
                table: "voucher_series",
                column: "FinancialYearId");

            migrationBuilder.CreateIndex(
                name: "IX_voucher_series_scope_name",
                schema: "tenancy",
                table: "voucher_series",
                columns: new[] { "TenantId", "BranchId", "FinancialYearId", "VoucherType", "SeriesName" },
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_voucher_series_single_default",
                schema: "tenancy",
                table: "voucher_series",
                columns: new[] { "TenantId", "BranchId", "FinancialYearId", "VoucherType" },
                unique: true,
                filter: "\"IsDefault\" = true AND \"IsActive\" = true AND \"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_voucher_series_TenantId",
                schema: "tenancy",
                table: "voucher_series",
                column: "TenantId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "account_group_audits",
                schema: "accounting");

            migrationBuilder.DropTable(
                name: "inventory_settings",
                schema: "inventory");

            migrationBuilder.DropTable(
                name: "inventory_settings_audit",
                schema: "inventory");

            migrationBuilder.DropTable(
                name: "journal_lines",
                schema: "accounting");

            migrationBuilder.DropTable(
                name: "ledger_account_audits",
                schema: "accounting");

            migrationBuilder.DropTable(
                name: "tax_calculation_rows",
                schema: "taxes");

            migrationBuilder.DropTable(
                name: "tax_category_mappings",
                schema: "taxes");

            migrationBuilder.DropTable(
                name: "thermal_templates",
                schema: "orders");

            migrationBuilder.DropTable(
                name: "voucher_number_reservations",
                schema: "tenancy");

            migrationBuilder.DropTable(
                name: "journal_entries",
                schema: "accounting");

            migrationBuilder.DropTable(
                name: "ledger_accounts",
                schema: "accounting");

            migrationBuilder.DropTable(
                name: "tax_rate_versions",
                schema: "taxes");

            migrationBuilder.DropTable(
                name: "tax_categories",
                schema: "taxes");

            migrationBuilder.DropTable(
                name: "voucher_series",
                schema: "tenancy");

            migrationBuilder.DropTable(
                name: "account_groups",
                schema: "accounting");

            migrationBuilder.DropTable(
                name: "tax_masters",
                schema: "taxes");

            migrationBuilder.DropTable(
                name: "financial_years",
                schema: "tenancy");

            migrationBuilder.DropColumn(
                name: "AddressLine1",
                schema: "tenancy",
                table: "companies");

            migrationBuilder.DropColumn(
                name: "AddressLine2",
                schema: "tenancy",
                table: "companies");

            migrationBuilder.DropColumn(
                name: "BaseCurrency",
                schema: "tenancy",
                table: "companies");

            migrationBuilder.DropColumn(
                name: "City",
                schema: "tenancy",
                table: "companies");

            migrationBuilder.DropColumn(
                name: "ContactPerson",
                schema: "tenancy",
                table: "companies");

            migrationBuilder.DropColumn(
                name: "CountryCode",
                schema: "tenancy",
                table: "companies");

            migrationBuilder.DropColumn(
                name: "DefaultTaxRate",
                schema: "tenancy",
                table: "companies");

            migrationBuilder.DropColumn(
                name: "EmailAddress",
                schema: "tenancy",
                table: "companies");

            migrationBuilder.DropColumn(
                name: "MobileNumber",
                schema: "tenancy",
                table: "companies");

            migrationBuilder.DropColumn(
                name: "PostalCode",
                schema: "tenancy",
                table: "companies");

            migrationBuilder.DropColumn(
                name: "StateRegion",
                schema: "tenancy",
                table: "companies");

            migrationBuilder.DropColumn(
                name: "TaxInclusivePricing",
                schema: "tenancy",
                table: "companies");

            migrationBuilder.DropColumn(
                name: "TaxRegistrationNumber",
                schema: "tenancy",
                table: "companies");

            migrationBuilder.DropColumn(
                name: "TaxType",
                schema: "tenancy",
                table: "companies");

            migrationBuilder.DropColumn(
                name: "Website",
                schema: "tenancy",
                table: "companies");

            migrationBuilder.DropColumn(
                name: "WhatsAppNumber",
                schema: "tenancy",
                table: "companies");
        }
    }
}
