using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace PosSaas.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SignupV2CompanyIndustryAndInventoryAccounts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // "supermarket" (a coming-soon stub) is replaced by "inventory-accounts" and "retail-pos"; drop any rows that
            // point at it before its catalogue entry goes (company_modules has a foreign key to module_definitions).
            migrationBuilder.Sql("DELETE FROM module_registry.company_modules WHERE \"ModuleKey\" = 'supermarket';");

            migrationBuilder.DeleteData(
                schema: "module_registry",
                table: "module_definitions",
                keyColumn: "Key",
                keyValue: "supermarket");

            migrationBuilder.AddColumn<string>(
                name: "BusinessName",
                schema: "identity",
                table: "users",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "EmailVerified",
                schema: "identity",
                table: "users",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "PhoneCountryCode",
                schema: "identity",
                table: "users",
                type: "character varying(8)",
                maxLength: 8,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReferralCode",
                schema: "identity",
                table: "users",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "WhatsAppCountryCode",
                schema: "identity",
                table: "users",
                type: "character varying(8)",
                maxLength: 8,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "WhatsAppNumber",
                schema: "identity",
                table: "users",
                type: "character varying(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "Persistent",
                schema: "identity",
                table: "refresh_tokens",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsAlwaysOn",
                schema: "module_registry",
                table: "module_definitions",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "Address",
                schema: "tenancy",
                table: "companies",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Industry",
                schema: "tenancy",
                table: "companies",
                type: "character varying(32)",
                maxLength: 32,
                nullable: true);

            // Business type is gone (spec v2); keep what it said as the optional industry, then drop it.
            migrationBuilder.Sql("""
                UPDATE tenancy.companies SET "Industry" = CASE "BusinessType"
                    WHEN 'Laundry' THEN 'laundry'
                    WHEN 'Supermarket' THEN 'supermarket'
                    WHEN 'Restaurant' THEN 'restaurant'
                    WHEN 'Gym' THEN 'gym'
                    WHEN 'VanSales' THEN 'distribution'
                END;
                """);

            migrationBuilder.DropColumn(
                name: "BusinessType",
                schema: "tenancy",
                table: "companies");

            migrationBuilder.UpdateData(
                schema: "module_registry",
                table: "module_definitions",
                keyColumn: "Key",
                keyValue: "crm",
                columns: new[] { "IsAlwaysOn", "SortOrder" },
                values: new object[] { false, 8 });

            migrationBuilder.UpdateData(
                schema: "module_registry",
                table: "module_definitions",
                keyColumn: "Key",
                keyValue: "gym",
                columns: new[] { "IsAlwaysOn", "RequiresKeys", "SortOrder" },
                values: new object[] { false, new[] { "inventory-accounts" }, 6 });

            migrationBuilder.UpdateData(
                schema: "module_registry",
                table: "module_definitions",
                keyColumn: "Key",
                keyValue: "laundry",
                columns: new[] { "IsAlwaysOn", "RequiresKeys", "SortOrder" },
                values: new object[] { false, new[] { "inventory-accounts" }, 2 });

            migrationBuilder.UpdateData(
                schema: "module_registry",
                table: "module_definitions",
                keyColumn: "Key",
                keyValue: "restaurant",
                columns: new[] { "IsAlwaysOn", "RequiresKeys", "SortOrder" },
                values: new object[] { false, new[] { "inventory-accounts" }, 4 });

            migrationBuilder.UpdateData(
                schema: "module_registry",
                table: "module_definitions",
                keyColumn: "Key",
                keyValue: "van-sales",
                columns: new[] { "IsAlwaysOn", "RequiresKeys", "SortOrder" },
                values: new object[] { false, new[] { "inventory-accounts" }, 7 });

            migrationBuilder.UpdateData(
                schema: "module_registry",
                table: "module_definitions",
                keyColumn: "Key",
                keyValue: "waiter",
                column: "IsAlwaysOn",
                value: false);

            migrationBuilder.InsertData(
                schema: "module_registry",
                table: "module_definitions",
                columns: new[] { "Key", "Color", "DescriptionKey", "Icon", "IsAlwaysOn", "IsComingSoon", "Name", "NameKey", "RequiresKeys", "SortOrder" },
                values: new object[,]
                {
                    { "inventory-accounts", "#2563EB", "modules.inventory-accounts.description", "boxes", true, false, "Inventory & Accounts", "modules.inventory-accounts.name", new string[0], 1 },
                    { "retail-pos", "#16A34A", "modules.retail-pos.description", "shopping-cart", false, true, "Retail POS", "modules.retail-pos.name", new[] { "inventory-accounts" }, 3 }
                });

            migrationBuilder.UpdateData(
                schema: "subscriptions",
                table: "plans",
                keyColumn: "Id",
                keyValue: new Guid("0193f0a0-0000-7000-8000-000000000001"),
                column: "AllowedModuleKeys",
                value: new[] { "inventory-accounts", "laundry" });

            migrationBuilder.UpdateData(
                schema: "subscriptions",
                table: "plans",
                keyColumn: "Id",
                keyValue: new Guid("0193f0a0-0000-7000-8000-000000000002"),
                column: "AllowedModuleKeys",
                value: new[] { "inventory-accounts", "laundry" });

            migrationBuilder.UpdateData(
                schema: "subscriptions",
                table: "plans",
                keyColumn: "Id",
                keyValue: new Guid("0193f0a0-0000-7000-8000-000000000003"),
                column: "AllowedModuleKeys",
                value: new[] { "inventory-accounts", "laundry", "retail-pos", "restaurant", "waiter", "gym", "van-sales", "crm" });

            // Inventory & Accounts is always on: enable it for every existing company.
            migrationBuilder.Sql("""
                INSERT INTO module_registry.company_modules ("Id", "TenantId", "ModuleKey", "Status", "EnabledAt", "CreatedAt", "IsDeleted")
                SELECT gen_random_uuid(), c."Id", 'inventory-accounts', 'Active', now() at time zone 'utc', now() at time zone 'utc', false
                FROM tenancy.companies c
                WHERE NOT EXISTS (
                    SELECT 1 FROM module_registry.company_modules m
                    WHERE m."TenantId" = c."Id" AND m."ModuleKey" = 'inventory-accounts' AND NOT m."IsDeleted");
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DELETE FROM module_registry.company_modules WHERE \"ModuleKey\" IN ('inventory-accounts', 'retail-pos');");

            migrationBuilder.DeleteData(
                schema: "module_registry",
                table: "module_definitions",
                keyColumn: "Key",
                keyValue: "inventory-accounts");

            migrationBuilder.DeleteData(
                schema: "module_registry",
                table: "module_definitions",
                keyColumn: "Key",
                keyValue: "retail-pos");

            migrationBuilder.DropColumn(
                name: "BusinessName",
                schema: "identity",
                table: "users");

            migrationBuilder.DropColumn(
                name: "EmailVerified",
                schema: "identity",
                table: "users");

            migrationBuilder.DropColumn(
                name: "PhoneCountryCode",
                schema: "identity",
                table: "users");

            migrationBuilder.DropColumn(
                name: "ReferralCode",
                schema: "identity",
                table: "users");

            migrationBuilder.DropColumn(
                name: "WhatsAppCountryCode",
                schema: "identity",
                table: "users");

            migrationBuilder.DropColumn(
                name: "WhatsAppNumber",
                schema: "identity",
                table: "users");

            migrationBuilder.DropColumn(
                name: "Persistent",
                schema: "identity",
                table: "refresh_tokens");

            migrationBuilder.DropColumn(
                name: "IsAlwaysOn",
                schema: "module_registry",
                table: "module_definitions");

            migrationBuilder.DropColumn(
                name: "Address",
                schema: "tenancy",
                table: "companies");

            migrationBuilder.AddColumn<string>(
                name: "BusinessType",
                schema: "tenancy",
                table: "companies",
                type: "character varying(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "Laundry");

            migrationBuilder.Sql("""
                UPDATE tenancy.companies SET "BusinessType" = CASE "Industry"
                    WHEN 'supermarket' THEN 'Supermarket'
                    WHEN 'restaurant' THEN 'Restaurant'
                    WHEN 'gym' THEN 'Gym'
                    WHEN 'distribution' THEN 'VanSales'
                    ELSE 'Laundry'
                END;
                """);

            migrationBuilder.DropColumn(
                name: "Industry",
                schema: "tenancy",
                table: "companies");

            migrationBuilder.UpdateData(
                schema: "module_registry",
                table: "module_definitions",
                keyColumn: "Key",
                keyValue: "crm",
                column: "SortOrder",
                value: 7);

            migrationBuilder.UpdateData(
                schema: "module_registry",
                table: "module_definitions",
                keyColumn: "Key",
                keyValue: "gym",
                columns: new[] { "RequiresKeys", "SortOrder" },
                values: new object[] { new string[0], 4 });

            migrationBuilder.UpdateData(
                schema: "module_registry",
                table: "module_definitions",
                keyColumn: "Key",
                keyValue: "laundry",
                columns: new[] { "RequiresKeys", "SortOrder" },
                values: new object[] { new string[0], 3 });

            migrationBuilder.UpdateData(
                schema: "module_registry",
                table: "module_definitions",
                keyColumn: "Key",
                keyValue: "restaurant",
                columns: new[] { "RequiresKeys", "SortOrder" },
                values: new object[] { new string[0], 2 });

            migrationBuilder.UpdateData(
                schema: "module_registry",
                table: "module_definitions",
                keyColumn: "Key",
                keyValue: "van-sales",
                columns: new[] { "RequiresKeys", "SortOrder" },
                values: new object[] { new string[0], 6 });

            migrationBuilder.InsertData(
                schema: "module_registry",
                table: "module_definitions",
                columns: new[] { "Key", "Color", "DescriptionKey", "Icon", "IsComingSoon", "Name", "NameKey", "RequiresKeys", "SortOrder" },
                values: new object[] { "supermarket", "#2563EB", "modules.supermarket.description", "shopping-cart", true, "Supermarket POS", "modules.supermarket.name", new string[0], 1 });

            migrationBuilder.UpdateData(
                schema: "subscriptions",
                table: "plans",
                keyColumn: "Id",
                keyValue: new Guid("0193f0a0-0000-7000-8000-000000000001"),
                column: "AllowedModuleKeys",
                value: new[] { "laundry" });

            migrationBuilder.UpdateData(
                schema: "subscriptions",
                table: "plans",
                keyColumn: "Id",
                keyValue: new Guid("0193f0a0-0000-7000-8000-000000000002"),
                column: "AllowedModuleKeys",
                value: new[] { "laundry" });

            migrationBuilder.UpdateData(
                schema: "subscriptions",
                table: "plans",
                keyColumn: "Id",
                keyValue: new Guid("0193f0a0-0000-7000-8000-000000000003"),
                column: "AllowedModuleKeys",
                value: new[] { "laundry", "supermarket", "restaurant", "waiter", "gym", "van-sales", "crm" });
        }
    }
}
