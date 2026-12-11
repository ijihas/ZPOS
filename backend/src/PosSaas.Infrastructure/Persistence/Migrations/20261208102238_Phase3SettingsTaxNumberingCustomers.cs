using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PosSaas.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Phase3SettingsTaxNumberingCustomers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "MaxDiscountPercent",
                schema: "identity",
                table: "roles",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            // Customer phones become required, normalized (digits, optional leading "+") and at most 20 characters.
            // Rows without a usable phone get a unique placeholder from their id so the unique index can be built.
            migrationBuilder.Sql("""
                UPDATE customers.customers
                SET "Phone" = left(regexp_replace("Phone", '[^0-9+]', '', 'g'), 20)
                WHERE "Phone" IS NOT NULL;
                UPDATE customers.customers
                SET "Phone" = left(regexp_replace("Id"::text, '[^0-9]', '', 'g'), 15)
                WHERE "Phone" IS NULL OR length(regexp_replace("Phone", '[^0-9]', '', 'g')) < 6;
                """);

            migrationBuilder.AlterColumn<string>(
                name: "Phone",
                schema: "customers",
                table: "customers",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "character varying(32)",
                oldMaxLength: 32,
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AlternatePhone",
                schema: "customers",
                table: "customers",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Balance",
                schema: "customers",
                table: "customers",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CreditLimit",
                schema: "customers",
                table: "customers",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Notes",
                schema: "customers",
                table: "customers",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PreferredLanguage",
                schema: "customers",
                table: "customers",
                type: "character varying(5)",
                maxLength: 5,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "StateCode",
                schema: "customers",
                table: "customers",
                type: "character varying(2)",
                maxLength: 2,
                nullable: true);

            migrationBuilder.AddColumn<List<string>>(
                name: "Tags",
                schema: "customers",
                table: "customers",
                type: "text[]",
                nullable: false);

            migrationBuilder.AddColumn<string>(
                name: "TaxNumber",
                schema: "customers",
                table: "customers",
                type: "character varying(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Email",
                schema: "tenancy",
                table: "companies",
                type: "character varying(256)",
                maxLength: 256,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Phone",
                schema: "tenancy",
                table: "companies",
                type: "character varying(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "StateCode",
                schema: "tenancy",
                table: "companies",
                type: "character varying(2)",
                maxLength: 2,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "company_settings",
                schema: "tenancy",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PricesIncludeTax = table.Column<bool>(type: "boolean", nullable: false),
                    DefaultTaxRate = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    ReceiptHeader = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ReceiptFooter = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ReceiptShowLogo = table.Column<bool>(type: "boolean", nullable: false),
                    ReceiptShowTaxBreakdown = table.Column<bool>(type: "boolean", nullable: false),
                    ReceiptBilingual = table.Column<bool>(type: "boolean", nullable: false),
                    FinancialYearStartMonth = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_company_settings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_company_settings_companies_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "tenancy",
                        principalTable: "companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "customer_addresses",
                schema: "customers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Label = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Line = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    City = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    PostalCode = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    IsDefault = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_customer_addresses", x => x.Id);
                    table.ForeignKey(
                        name: "FK_customer_addresses_customers_CustomerId",
                        column: x => x.CustomerId,
                        principalSchema: "customers",
                        principalTable: "customers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "document_sequences",
                schema: "tenancy",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: false),
                    DocumentType = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    FinancialYear = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: false),
                    LastNumber = table.Column<long>(type: "bigint", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_document_sequences", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "numbering_rules",
                schema: "tenancy",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DocumentType = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Prefix = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    Padding = table.Column<int>(type: "integer", nullable: false),
                    IncludeBranchCode = table.Column<bool>(type: "boolean", nullable: false),
                    IncludeFinancialYear = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_numbering_rules", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "payment_methods",
                schema: "tenancy",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Kind = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    Name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    AsksForReference = table.Column<bool>(type: "boolean", nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_payment_methods", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_customers_Tags",
                schema: "customers",
                table: "customers",
                column: "Tags")
                .Annotation("Npgsql:IndexMethod", "gin");

            migrationBuilder.CreateIndex(
                name: "IX_customers_TenantId_Name",
                schema: "customers",
                table: "customers",
                columns: new[] { "TenantId", "Name" });

            migrationBuilder.CreateIndex(
                name: "IX_customers_TenantId_Phone",
                schema: "customers",
                table: "customers",
                columns: new[] { "TenantId", "Phone" },
                unique: true,
                filter: "NOT \"IsDeleted\"");

            migrationBuilder.CreateIndex(
                name: "IX_company_settings_TenantId",
                schema: "tenancy",
                table: "company_settings",
                column: "TenantId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_customer_addresses_CustomerId",
                schema: "customers",
                table: "customer_addresses",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_customer_addresses_TenantId",
                schema: "customers",
                table: "customer_addresses",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_document_sequences_key",
                schema: "tenancy",
                table: "document_sequences",
                columns: new[] { "TenantId", "BranchId", "DocumentType", "FinancialYear" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_document_sequences_TenantId",
                schema: "tenancy",
                table: "document_sequences",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_numbering_rules_TenantId",
                schema: "tenancy",
                table: "numbering_rules",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_numbering_rules_TenantId_DocumentType",
                schema: "tenancy",
                table: "numbering_rules",
                columns: new[] { "TenantId", "DocumentType" },
                unique: true,
                filter: "NOT \"IsDeleted\"");

            migrationBuilder.CreateIndex(
                name: "IX_payment_methods_TenantId",
                schema: "tenancy",
                table: "payment_methods",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_payment_methods_TenantId_Name",
                schema: "tenancy",
                table: "payment_methods",
                columns: new[] { "TenantId", "Name" },
                unique: true,
                filter: "NOT \"IsDeleted\"");

            // ---- Backfill for companies created before Phase 3 (new companies get the same from OnboardingService) ----

            // India: the company's GST state is the first two digits of its GSTIN.
            migrationBuilder.Sql("""
                UPDATE tenancy.companies SET "StateCode" = left("TaxRegistrationNo", 2)
                WHERE "Country" = 'IN' AND "TaxRegistrationNo" ~ '^[0-9]{2}[A-Z]{5}[0-9]{4}[A-Z][1-9A-Z]Z[0-9A-Z]$';
                """);

            // Settings: inclusive prices, 18 % GST in India or the country's VAT rate, April financial year in India.
            migrationBuilder.Sql("""
                INSERT INTO tenancy.company_settings ("Id", "TenantId", "CreatedAt", "IsDeleted", "PricesIncludeTax", "DefaultTaxRate",
                    "ReceiptShowLogo", "ReceiptShowTaxBreakdown", "ReceiptBilingual", "FinancialYearStartMonth")
                SELECT gen_random_uuid(), c."Id", now(), FALSE, TRUE,
                    CASE WHEN c."TaxMode" = 'IndiaGST' THEN 18
                         WHEN c."TaxMode" = 'GCCVAT' THEN CASE c."Country" WHEN 'AE' THEN 5 WHEN 'SA' THEN 15 WHEN 'OM' THEN 5 WHEN 'BH' THEN 10 ELSE 0 END
                         ELSE 0 END,
                    TRUE, TRUE, c."DefaultLanguage" = 'ar', CASE WHEN c."Country" = 'IN' THEN 4 ELSE 1 END
                FROM tenancy.companies c
                WHERE NOT EXISTS (SELECT 1 FROM tenancy.company_settings s WHERE s."TenantId" = c."Id");
                """);

            // Payment methods: cash, card, UPI (India), bank transfer, credit (on account).
            migrationBuilder.Sql("""
                INSERT INTO tenancy.payment_methods ("Id", "TenantId", "CreatedAt", "IsDeleted", "Kind", "Name", "IsActive", "AsksForReference", "SortOrder")
                SELECT gen_random_uuid(), c."Id", now(), FALSE, m.kind, m.name, TRUE, m.reference, m.sort
                FROM tenancy.companies c
                CROSS JOIN (VALUES ('Cash', 'Cash', FALSE, 0), ('Card', 'Card', TRUE, 1), ('Upi', 'UPI', TRUE, 2),
                                   ('BankTransfer', 'Bank transfer', TRUE, 3), ('Credit', 'Credit (on account)', FALSE, 4)) AS m(kind, name, reference, sort)
                WHERE (m.kind <> 'Upi' OR c."Country" = 'IN')
                  AND NOT EXISTS (SELECT 1 FROM tenancy.payment_methods p WHERE p."TenantId" = c."Id");
                """);

            // Max discount per system role (spec 5.6): Owner 100, Manager 50, Cashier 10, Waiter 5, Staff 0.
            migrationBuilder.Sql("""
                UPDATE identity.roles SET "MaxDiscountPercent" = CASE "SystemRole"
                    WHEN 'Owner' THEN 100 WHEN 'Manager' THEN 50 WHEN 'Cashier' THEN 10 WHEN 'Waiter' THEN 5 ELSE 0 END
                WHERE "SystemRole" IS NOT NULL;
                """);

            // New permission customers.credit_limit for every Manager role (its default grant).
            migrationBuilder.Sql("""
                INSERT INTO identity.role_permissions ("Id", "RoleId", "Permission", "CreatedAt", "TenantId", "IsDeleted")
                SELECT gen_random_uuid(), r."Id", 'customers.credit_limit', now(), r."TenantId", FALSE
                FROM identity.roles r
                WHERE r."SystemRole" = 'Manager' AND NOT r."IsDeleted"
                  AND NOT EXISTS (SELECT 1 FROM identity.role_permissions p
                                  WHERE p."RoleId" = r."Id" AND p."Permission" = 'customers.credit_limit' AND NOT p."IsDeleted");
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""DELETE FROM identity.role_permissions WHERE "Permission" = 'customers.credit_limit';""");

            migrationBuilder.DropTable(
                name: "company_settings",
                schema: "tenancy");

            migrationBuilder.DropTable(
                name: "customer_addresses",
                schema: "customers");

            migrationBuilder.DropTable(
                name: "document_sequences",
                schema: "tenancy");

            migrationBuilder.DropTable(
                name: "numbering_rules",
                schema: "tenancy");

            migrationBuilder.DropTable(
                name: "payment_methods",
                schema: "tenancy");

            migrationBuilder.DropIndex(
                name: "IX_customers_Tags",
                schema: "customers",
                table: "customers");

            migrationBuilder.DropIndex(
                name: "IX_customers_TenantId_Name",
                schema: "customers",
                table: "customers");

            migrationBuilder.DropIndex(
                name: "IX_customers_TenantId_Phone",
                schema: "customers",
                table: "customers");

            migrationBuilder.DropColumn(
                name: "MaxDiscountPercent",
                schema: "identity",
                table: "roles");

            migrationBuilder.DropColumn(
                name: "AlternatePhone",
                schema: "customers",
                table: "customers");

            migrationBuilder.DropColumn(
                name: "Balance",
                schema: "customers",
                table: "customers");

            migrationBuilder.DropColumn(
                name: "CreditLimit",
                schema: "customers",
                table: "customers");

            migrationBuilder.DropColumn(
                name: "Notes",
                schema: "customers",
                table: "customers");

            migrationBuilder.DropColumn(
                name: "PreferredLanguage",
                schema: "customers",
                table: "customers");

            migrationBuilder.DropColumn(
                name: "StateCode",
                schema: "customers",
                table: "customers");

            migrationBuilder.DropColumn(
                name: "Tags",
                schema: "customers",
                table: "customers");

            migrationBuilder.DropColumn(
                name: "TaxNumber",
                schema: "customers",
                table: "customers");

            migrationBuilder.DropColumn(
                name: "Email",
                schema: "tenancy",
                table: "companies");

            migrationBuilder.DropColumn(
                name: "Phone",
                schema: "tenancy",
                table: "companies");

            migrationBuilder.DropColumn(
                name: "StateCode",
                schema: "tenancy",
                table: "companies");

            migrationBuilder.AlterColumn<string>(
                name: "Phone",
                schema: "customers",
                table: "customers",
                type: "character varying(32)",
                maxLength: 32,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(20)",
                oldMaxLength: 20);
        }
    }
}
