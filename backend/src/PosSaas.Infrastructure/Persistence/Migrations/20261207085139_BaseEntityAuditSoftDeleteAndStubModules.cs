using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PosSaas.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class BaseEntityAuditSoftDeleteAndStubModules : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "barcodes",
                schema: "supermarket");

            migrationBuilder.DropTable(
                name: "kots",
                schema: "restaurant");

            migrationBuilder.DropTable(
                name: "leads",
                schema: "crm");

            migrationBuilder.DropTable(
                name: "members",
                schema: "gym");

            migrationBuilder.DropTable(
                name: "routes",
                schema: "van_sales");

            migrationBuilder.DropTable(
                name: "tables",
                schema: "restaurant");

            migrationBuilder.DropTable(
                name: "waiter_orders",
                schema: "waiter");

            migrationBuilder.AddColumn<Guid>(
                name: "CreatedByUserId",
                schema: "sync",
                table: "sync_checkpoints",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                schema: "sync",
                table: "sync_checkpoints",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "CreatedByUserId",
                schema: "reports",
                table: "saved_reports",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                schema: "reports",
                table: "saved_reports",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "CreatedByUserId",
                schema: "identity",
                table: "roles",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                schema: "identity",
                table: "roles",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "CreatedByUserId",
                schema: "identity",
                table: "role_permissions",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                schema: "identity",
                table: "role_permissions",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "CreatedByUserId",
                schema: "catalog",
                table: "products",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                schema: "catalog",
                table: "products",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "CreatedByUserId",
                schema: "orders",
                table: "orders",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                schema: "orders",
                table: "orders",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsComingSoon",
                schema: "module_registry",
                table: "module_definitions",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "CreatedByUserId",
                schema: "laundry",
                table: "laundry_orders",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                schema: "laundry",
                table: "laundry_orders",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "CreatedByUserId",
                schema: "customers",
                table: "customers",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                schema: "customers",
                table: "customers",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "CreatedByUserId",
                schema: "zoho_crm",
                table: "connections",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                schema: "zoho_crm",
                table: "connections",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "CreatedByUserId",
                schema: "module_registry",
                table: "company_modules",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                schema: "module_registry",
                table: "company_modules",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "CreatedByUserId",
                schema: "tenancy",
                table: "branches",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                schema: "tenancy",
                table: "branches",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.UpdateData(
                schema: "module_registry",
                table: "module_definitions",
                keyColumn: "Key",
                keyValue: "crm",
                column: "IsComingSoon",
                value: true);

            migrationBuilder.UpdateData(
                schema: "module_registry",
                table: "module_definitions",
                keyColumn: "Key",
                keyValue: "gym",
                column: "IsComingSoon",
                value: true);

            migrationBuilder.UpdateData(
                schema: "module_registry",
                table: "module_definitions",
                keyColumn: "Key",
                keyValue: "laundry",
                column: "IsComingSoon",
                value: false);

            migrationBuilder.UpdateData(
                schema: "module_registry",
                table: "module_definitions",
                keyColumn: "Key",
                keyValue: "restaurant",
                column: "IsComingSoon",
                value: true);

            migrationBuilder.UpdateData(
                schema: "module_registry",
                table: "module_definitions",
                keyColumn: "Key",
                keyValue: "supermarket",
                column: "IsComingSoon",
                value: true);

            migrationBuilder.UpdateData(
                schema: "module_registry",
                table: "module_definitions",
                keyColumn: "Key",
                keyValue: "van-sales",
                column: "IsComingSoon",
                value: true);

            migrationBuilder.UpdateData(
                schema: "module_registry",
                table: "module_definitions",
                keyColumn: "Key",
                keyValue: "waiter",
                column: "IsComingSoon",
                value: true);

            // Coming-soon modules can no longer be enabled; switch off any that were turned on during prototyping.
            migrationBuilder.Sql(@"UPDATE module_registry.company_modules SET ""Status"" = 'Disabled'
                WHERE ""Status"" = 'Active'
                  AND ""ModuleKey"" IN (SELECT ""Key"" FROM module_registry.module_definitions WHERE ""IsComingSoon"");");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CreatedByUserId",
                schema: "sync",
                table: "sync_checkpoints");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                schema: "sync",
                table: "sync_checkpoints");

            migrationBuilder.DropColumn(
                name: "CreatedByUserId",
                schema: "reports",
                table: "saved_reports");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                schema: "reports",
                table: "saved_reports");

            migrationBuilder.DropColumn(
                name: "CreatedByUserId",
                schema: "identity",
                table: "roles");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                schema: "identity",
                table: "roles");

            migrationBuilder.DropColumn(
                name: "CreatedByUserId",
                schema: "identity",
                table: "role_permissions");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                schema: "identity",
                table: "role_permissions");

            migrationBuilder.DropColumn(
                name: "CreatedByUserId",
                schema: "catalog",
                table: "products");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                schema: "catalog",
                table: "products");

            migrationBuilder.DropColumn(
                name: "CreatedByUserId",
                schema: "orders",
                table: "orders");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                schema: "orders",
                table: "orders");

            migrationBuilder.DropColumn(
                name: "IsComingSoon",
                schema: "module_registry",
                table: "module_definitions");

            migrationBuilder.DropColumn(
                name: "CreatedByUserId",
                schema: "laundry",
                table: "laundry_orders");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                schema: "laundry",
                table: "laundry_orders");

            migrationBuilder.DropColumn(
                name: "CreatedByUserId",
                schema: "customers",
                table: "customers");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                schema: "customers",
                table: "customers");

            migrationBuilder.DropColumn(
                name: "CreatedByUserId",
                schema: "zoho_crm",
                table: "connections");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                schema: "zoho_crm",
                table: "connections");

            migrationBuilder.DropColumn(
                name: "CreatedByUserId",
                schema: "module_registry",
                table: "company_modules");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                schema: "module_registry",
                table: "company_modules");

            migrationBuilder.DropColumn(
                name: "CreatedByUserId",
                schema: "tenancy",
                table: "branches");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                schema: "tenancy",
                table: "branches");

            migrationBuilder.EnsureSchema(
                name: "supermarket");

            migrationBuilder.EnsureSchema(
                name: "restaurant");

            migrationBuilder.EnsureSchema(
                name: "crm");

            migrationBuilder.EnsureSchema(
                name: "gym");

            migrationBuilder.EnsureSchema(
                name: "van_sales");

            migrationBuilder.EnsureSchema(
                name: "waiter");

            migrationBuilder.CreateTable(
                name: "barcodes",
                schema: "supermarket",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_barcodes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "kots",
                schema: "restaurant",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Number = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    TableId = table.Column<Guid>(type: "uuid", nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_kots", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "leads",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Phone = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    Stage = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_leads", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "members",
                schema: "gym",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    FullName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    MemberNumber = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Phone = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_members", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "routes",
                schema: "van_sales",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    VehicleNumber = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_routes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "tables",
                schema: "restaurant",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Seats = table.Column<int>(type: "integer", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tables", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "waiter_orders",
                schema: "waiter",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    TableId = table.Column<Guid>(type: "uuid", nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    WaiterUserId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_waiter_orders", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_barcodes_TenantId",
                schema: "supermarket",
                table: "barcodes",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_barcodes_TenantId_Code",
                schema: "supermarket",
                table: "barcodes",
                columns: new[] { "TenantId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_kots_TenantId",
                schema: "restaurant",
                table: "kots",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_leads_TenantId",
                schema: "crm",
                table: "leads",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_members_TenantId",
                schema: "gym",
                table: "members",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_members_TenantId_MemberNumber",
                schema: "gym",
                table: "members",
                columns: new[] { "TenantId", "MemberNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_routes_TenantId",
                schema: "van_sales",
                table: "routes",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_tables_TenantId",
                schema: "restaurant",
                table: "tables",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_waiter_orders_TenantId",
                schema: "waiter",
                table: "waiter_orders",
                column: "TenantId");
        }
    }
}
