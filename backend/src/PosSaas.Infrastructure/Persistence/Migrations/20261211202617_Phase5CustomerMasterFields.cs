using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PosSaas.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Phase5CustomerMasterFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Code",
                schema: "customers",
                table: "customers",
                type: "character varying(40)",
                maxLength: 40,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Country",
                schema: "customers",
                table: "customers",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                schema: "customers",
                table: "customers",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<int>(
                name: "LoyaltyPoints",
                schema: "customers",
                table: "customers",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "NameAr",
                schema: "customers",
                table: "customers",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "OpeningBalance",
                schema: "customers",
                table: "customers",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "PaymentTermsDays",
                schema: "customers",
                table: "customers",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "Type",
                schema: "customers",
                table: "customers",
                type: "character varying(16)",
                maxLength: 16,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "WhatsApp",
                schema: "customers",
                table: "customers",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            // Existing customers: type Retail, and codes CUS-000001… in the order they were added (per company); the
            // company's customer-code counter (all years, head office) continues after them.
            migrationBuilder.Sql("""
                UPDATE customers.customers SET "Type" = 'Retail' WHERE "Type" = '';

                UPDATE customers.customers c SET "Code" = 'CUS-' || lpad(n.rn::text, 6, '0')
                FROM (SELECT "Id", row_number() OVER (PARTITION BY "TenantId" ORDER BY "CreatedAt", "Id") AS rn
                      FROM customers.customers) n
                WHERE c."Id" = n."Id";

                INSERT INTO tenancy.document_sequences ("Id", "TenantId", "BranchId", "DocumentType", "FinancialYear", "LastNumber", "CreatedAt", "IsDeleted")
                SELECT gen_random_uuid(), c."TenantId", b."Id", 'customers.customer', 'all', count(*), now(), FALSE
                FROM customers.customers c
                JOIN tenancy.branches b ON b."TenantId" = c."TenantId" AND b."IsHeadOffice" AND NOT b."IsDeleted"
                GROUP BY c."TenantId", b."Id"
                ON CONFLICT ("TenantId", "BranchId", "DocumentType", "FinancialYear") DO NOTHING;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_customers_TenantId_Code",
                schema: "customers",
                table: "customers",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "NOT \"IsDeleted\"");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_customers_TenantId_Code",
                schema: "customers",
                table: "customers");

            migrationBuilder.DropColumn(
                name: "Code",
                schema: "customers",
                table: "customers");

            migrationBuilder.DropColumn(
                name: "Country",
                schema: "customers",
                table: "customers");

            migrationBuilder.DropColumn(
                name: "IsActive",
                schema: "customers",
                table: "customers");

            migrationBuilder.DropColumn(
                name: "LoyaltyPoints",
                schema: "customers",
                table: "customers");

            migrationBuilder.DropColumn(
                name: "NameAr",
                schema: "customers",
                table: "customers");

            migrationBuilder.DropColumn(
                name: "OpeningBalance",
                schema: "customers",
                table: "customers");

            migrationBuilder.DropColumn(
                name: "PaymentTermsDays",
                schema: "customers",
                table: "customers");

            migrationBuilder.DropColumn(
                name: "Type",
                schema: "customers",
                table: "customers");

            migrationBuilder.DropColumn(
                name: "WhatsApp",
                schema: "customers",
                table: "customers");
        }
    }
}
