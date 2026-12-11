using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace PosSaas.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AccountsBranchesRolesPlansAndAuditLog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_users_Email",
                schema: "identity",
                table: "users");

            migrationBuilder.DropIndex(
                name: "IX_roles_TenantId_Name",
                schema: "identity",
                table: "roles");

            migrationBuilder.DropIndex(
                name: "IX_role_permissions_RoleId_Permission",
                schema: "identity",
                table: "role_permissions");

            migrationBuilder.DropIndex(
                name: "IX_company_modules_TenantId_ModuleKey",
                schema: "module_registry",
                table: "company_modules");

            migrationBuilder.DropColumn(
                name: "MinimumPlan",
                schema: "module_registry",
                table: "module_definitions");

            migrationBuilder.EnsureSchema(
                name: "subscriptions");

            // EF scaffolded IsActive -> IsPlatformAdmin as a rename; they are unrelated columns.
            migrationBuilder.AddColumn<bool>(
                name: "IsPlatformAdmin",
                schema: "identity",
                table: "users",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.RenameColumn(
                name: "DisplayName",
                schema: "identity",
                table: "users",
                newName: "FullName");

            // EF scaffolded Plan -> TaxMode as a rename; the plan now lives in subscriptions.
            migrationBuilder.DropColumn(
                name: "Plan",
                schema: "tenancy",
                table: "companies");

            migrationBuilder.AddColumn<string>(
                name: "TaxMode",
                schema: "tenancy",
                table: "companies",
                type: "character varying(16)",
                maxLength: 16,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AlterColumn<string>(
                name: "PasswordHash",
                schema: "identity",
                table: "users",
                type: "character varying(512)",
                maxLength: 512,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(512)",
                oldMaxLength: 512);

            migrationBuilder.AlterColumn<string>(
                name: "Email",
                schema: "identity",
                table: "users",
                type: "character varying(256)",
                maxLength: 256,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(256)",
                oldMaxLength: 256);

            migrationBuilder.AddColumn<string>(
                name: "Phone",
                schema: "identity",
                table: "users",
                type: "character varying(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PreferredLanguage",
                schema: "identity",
                table: "users",
                type: "character varying(5)",
                maxLength: 5,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Status",
                schema: "identity",
                table: "users",
                type: "character varying(16)",
                maxLength: 16,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Username",
                schema: "identity",
                table: "users",
                type: "character varying(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "AllBranches",
                schema: "identity",
                table: "user_company_memberships",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "PinFailedAttempts",
                schema: "identity",
                table: "user_company_memberships",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "PinHash",
                schema: "identity",
                table: "user_company_memberships",
                type: "character varying(512)",
                maxLength: 512,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "PinLockedUntil",
                schema: "identity",
                table: "user_company_memberships",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SystemRole",
                schema: "identity",
                table: "roles",
                type: "character varying(16)",
                maxLength: 16,
                nullable: true);

            migrationBuilder.Sql(@"UPDATE identity.roles SET ""SystemRole"" = 'Owner' WHERE ""IsSystem"" AND ""Name"" = 'Owner';");

            migrationBuilder.DropColumn(
                name: "IsSystem",
                schema: "identity",
                table: "roles");

            migrationBuilder.AddColumn<string>(
                name: "Country",
                schema: "tenancy",
                table: "companies",
                type: "character varying(2)",
                maxLength: 2,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<Guid>(
                name: "CreatedByUserId",
                schema: "tenancy",
                table: "companies",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Currency",
                schema: "tenancy",
                table: "companies",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "SuspensionReason",
                schema: "tenancy",
                table: "companies",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TaxRegistrationNo",
                schema: "tenancy",
                table: "companies",
                type: "character varying(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Timezone",
                schema: "tenancy",
                table: "companies",
                type: "character varying(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "");

            migrationBuilder.Sql(@"
UPDATE tenancy.branches b SET ""Code"" = 'BR' || n.rn
FROM (SELECT ""Id"", row_number() OVER (PARTITION BY ""TenantId"" ORDER BY ""IsHeadOffice"" DESC, ""CreatedAt"") AS rn
      FROM tenancy.branches) n
WHERE b.""Id"" = n.""Id"" AND (b.""Code"" IS NULL OR b.""Code"" = '' OR length(b.""Code"") > 16);");

            migrationBuilder.AlterColumn<string>(
                name: "Code",
                schema: "tenancy",
                table: "branches",
                type: "character varying(16)",
                maxLength: 16,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "character varying(32)",
                oldMaxLength: 32,
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Address",
                schema: "tenancy",
                table: "branches",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Phone",
                schema: "tenancy",
                table: "branches",
                type: "character varying(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Status",
                schema: "tenancy",
                table: "branches",
                type: "character varying(16)",
                maxLength: 16,
                nullable: false,
                defaultValue: "");

            migrationBuilder.Sql(@"
UPDATE identity.users SET ""Status"" = CASE WHEN ""IsActive"" THEN 'Active' ELSE 'Disabled' END,
                          ""PreferredLanguage"" = 'en';
UPDATE identity.user_company_memberships m SET ""AllBranches"" = true
FROM identity.roles r WHERE m.""RoleId"" = r.""Id"" AND r.""SystemRole"" = 'Owner';
UPDATE tenancy.companies SET ""Country"" = 'IN' WHERE ""Country"" = '';
UPDATE tenancy.companies SET ""Currency"" = 'INR' WHERE ""Currency"" = '';
UPDATE tenancy.companies SET ""Timezone"" = 'Asia/Kolkata' WHERE ""Timezone"" = '';
UPDATE tenancy.companies SET ""TaxMode"" = CASE ""Country"" WHEN 'IN' THEN 'IndiaGST' ELSE 'None' END WHERE ""TaxMode"" = '';
UPDATE tenancy.companies SET ""BusinessType"" = CASE ""BusinessType""
    WHEN 'Retail' THEN 'Supermarket' WHEN 'RetailAndDistribution' THEN 'VanSales' WHEN 'Other' THEN 'Laundry'
    ELSE ""BusinessType"" END;
UPDATE tenancy.branches SET ""Status"" = 'Active' WHERE ""Status"" = '';");

            migrationBuilder.DropColumn(
                name: "IsActive",
                schema: "identity",
                table: "users");

            migrationBuilder.CreateTable(
                name: "audit_log",
                schema: "infra",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Action = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    EntityType = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    EntityId = table.Column<Guid>(type: "uuid", nullable: true),
                    Data = table.Column<string>(type: "jsonb", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_audit_log", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "plans",
                schema: "subscriptions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Key = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    MaxBranches = table.Column<int>(type: "integer", nullable: false),
                    MaxUsers = table.Column<int>(type: "integer", nullable: false),
                    AllowedModuleKeys = table.Column<string[]>(type: "text[]", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_plans", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "refresh_tokens",
                schema: "identity",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    TokenHash = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    FamilyId = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: true),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: true),
                    ExpiresAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    RevokedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    RevokedReason = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    ReplacedByTokenId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_refresh_tokens", x => x.Id);
                    table.ForeignKey(
                        name: "FK_refresh_tokens_users_UserId",
                        column: x => x.UserId,
                        principalSchema: "identity",
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "user_branch_access",
                schema: "identity",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MembershipId = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_branch_access", x => x.Id);
                    table.ForeignKey(
                        name: "FK_user_branch_access_branches_BranchId",
                        column: x => x.BranchId,
                        principalSchema: "tenancy",
                        principalTable: "branches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_user_branch_access_user_company_memberships_MembershipId",
                        column: x => x.MembershipId,
                        principalSchema: "identity",
                        principalTable: "user_company_memberships",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "company_subscriptions",
                schema: "subscriptions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PlanId = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    StartsAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    EndsAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_company_subscriptions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_company_subscriptions_companies_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "tenancy",
                        principalTable: "companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_company_subscriptions_plans_PlanId",
                        column: x => x.PlanId,
                        principalSchema: "subscriptions",
                        principalTable: "plans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "plan_prices",
                schema: "subscriptions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PlanId = table.Column<Guid>(type: "uuid", nullable: false),
                    Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    MonthlyPrice = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_plan_prices", x => x.Id);
                    table.ForeignKey(
                        name: "FK_plan_prices_plans_PlanId",
                        column: x => x.PlanId,
                        principalSchema: "subscriptions",
                        principalTable: "plans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                schema: "subscriptions",
                table: "plans",
                columns: new[] { "Id", "AllowedModuleKeys", "CreatedAt", "IsActive", "Key", "MaxBranches", "MaxUsers", "Name", "SortOrder", "UpdatedAt" },
                values: new object[,]
                {
                    { new Guid("0193f0a0-0000-7000-8000-000000000001"), new[] { "laundry" }, new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), true, "trial", 2, 5, "Trial", 1, null },
                    { new Guid("0193f0a0-0000-7000-8000-000000000002"), new[] { "laundry" }, new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), true, "starter", 1, 5, "Starter", 2, null },
                    { new Guid("0193f0a0-0000-7000-8000-000000000003"), new[] { "laundry", "supermarket", "restaurant", "waiter", "gym", "van-sales", "crm" }, new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), true, "professional", 5, 25, "Professional", 3, null }
                });

            migrationBuilder.InsertData(
                schema: "subscriptions",
                table: "plan_prices",
                columns: new[] { "Id", "CreatedAt", "Currency", "MonthlyPrice", "PlanId", "UpdatedAt" },
                values: new object[,]
                {
                    { new Guid("0193f0a0-0000-7000-8000-000000000010"), new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), "INR", 999m, new Guid("0193f0a0-0000-7000-8000-000000000002"), null },
                    { new Guid("0193f0a0-0000-7000-8000-000000000011"), new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), "AED", 59m, new Guid("0193f0a0-0000-7000-8000-000000000002"), null },
                    { new Guid("0193f0a0-0000-7000-8000-000000000012"), new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), "SAR", 59m, new Guid("0193f0a0-0000-7000-8000-000000000002"), null },
                    { new Guid("0193f0a0-0000-7000-8000-000000000013"), new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), "QAR", 59m, new Guid("0193f0a0-0000-7000-8000-000000000002"), null },
                    { new Guid("0193f0a0-0000-7000-8000-000000000014"), new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), "OMR", 6m, new Guid("0193f0a0-0000-7000-8000-000000000002"), null },
                    { new Guid("0193f0a0-0000-7000-8000-000000000015"), new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), "KWD", 5m, new Guid("0193f0a0-0000-7000-8000-000000000002"), null },
                    { new Guid("0193f0a0-0000-7000-8000-000000000016"), new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), "BHD", 6m, new Guid("0193f0a0-0000-7000-8000-000000000002"), null },
                    { new Guid("0193f0a0-0000-7000-8000-000000000020"), new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), "INR", 2499m, new Guid("0193f0a0-0000-7000-8000-000000000003"), null },
                    { new Guid("0193f0a0-0000-7000-8000-000000000021"), new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), "AED", 149m, new Guid("0193f0a0-0000-7000-8000-000000000003"), null },
                    { new Guid("0193f0a0-0000-7000-8000-000000000022"), new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), "SAR", 149m, new Guid("0193f0a0-0000-7000-8000-000000000003"), null },
                    { new Guid("0193f0a0-0000-7000-8000-000000000023"), new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), "QAR", 149m, new Guid("0193f0a0-0000-7000-8000-000000000003"), null },
                    { new Guid("0193f0a0-0000-7000-8000-000000000024"), new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), "OMR", 15m, new Guid("0193f0a0-0000-7000-8000-000000000003"), null },
                    { new Guid("0193f0a0-0000-7000-8000-000000000025"), new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), "KWD", 12m, new Guid("0193f0a0-0000-7000-8000-000000000003"), null },
                    { new Guid("0193f0a0-0000-7000-8000-000000000026"), new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), "BHD", 15m, new Guid("0193f0a0-0000-7000-8000-000000000003"), null }
                });

            migrationBuilder.Sql(@"
INSERT INTO subscriptions.company_subscriptions
    (""Id"", ""PlanId"", ""Status"", ""StartsAt"", ""EndsAt"", ""CreatedAt"", ""TenantId"", ""IsDeleted"")
SELECT gen_random_uuid(), '0193f0a0-0000-7000-8000-000000000001', 'Trial', now(), now() + interval '14 days', now(), c.""Id"", false
FROM tenancy.companies c
WHERE NOT EXISTS (SELECT 1 FROM subscriptions.company_subscriptions s WHERE s.""TenantId"" = c.""Id"");");

            migrationBuilder.CreateIndex(
                name: "IX_users_Email",
                schema: "identity",
                table: "users",
                column: "Email",
                unique: true,
                filter: "\"Email\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_users_Username",
                schema: "identity",
                table: "users",
                column: "Username",
                unique: true,
                filter: "\"Username\" IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_users_email_or_username",
                schema: "identity",
                table: "users",
                sql: "\"Email\" IS NOT NULL OR \"Username\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_roles_TenantId_Name",
                schema: "identity",
                table: "roles",
                columns: new[] { "TenantId", "Name" },
                unique: true,
                filter: "NOT \"IsDeleted\"");

            migrationBuilder.CreateIndex(
                name: "IX_role_permissions_RoleId_Permission",
                schema: "identity",
                table: "role_permissions",
                columns: new[] { "RoleId", "Permission" },
                unique: true,
                filter: "NOT \"IsDeleted\"");

            migrationBuilder.CreateIndex(
                name: "IX_company_modules_TenantId_ModuleKey",
                schema: "module_registry",
                table: "company_modules",
                columns: new[] { "TenantId", "ModuleKey" },
                unique: true,
                filter: "NOT \"IsDeleted\"");

            migrationBuilder.CreateIndex(
                name: "IX_companies_Status",
                schema: "tenancy",
                table: "companies",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_branches_TenantId_Code",
                schema: "tenancy",
                table: "branches",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "NOT \"IsDeleted\"");

            migrationBuilder.CreateIndex(
                name: "IX_audit_log_TenantId",
                schema: "infra",
                table: "audit_log",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_audit_log_TenantId_CreatedAt",
                schema: "infra",
                table: "audit_log",
                columns: new[] { "TenantId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_company_subscriptions_one_per_company",
                schema: "subscriptions",
                table: "company_subscriptions",
                column: "TenantId",
                unique: true,
                filter: "NOT \"IsDeleted\"");

            migrationBuilder.CreateIndex(
                name: "IX_company_subscriptions_PlanId",
                schema: "subscriptions",
                table: "company_subscriptions",
                column: "PlanId");

            migrationBuilder.CreateIndex(
                name: "IX_plan_prices_PlanId_Currency",
                schema: "subscriptions",
                table: "plan_prices",
                columns: new[] { "PlanId", "Currency" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_plans_Key",
                schema: "subscriptions",
                table: "plans",
                column: "Key",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_refresh_tokens_FamilyId",
                schema: "identity",
                table: "refresh_tokens",
                column: "FamilyId");

            migrationBuilder.CreateIndex(
                name: "IX_refresh_tokens_TokenHash",
                schema: "identity",
                table: "refresh_tokens",
                column: "TokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_refresh_tokens_UserId_CompanyId",
                schema: "identity",
                table: "refresh_tokens",
                columns: new[] { "UserId", "CompanyId" });

            migrationBuilder.CreateIndex(
                name: "IX_user_branch_access_BranchId",
                schema: "identity",
                table: "user_branch_access",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_user_branch_access_MembershipId_BranchId",
                schema: "identity",
                table: "user_branch_access",
                columns: new[] { "MembershipId", "BranchId" },
                unique: true,
                filter: "NOT \"IsDeleted\"");

            migrationBuilder.CreateIndex(
                name: "IX_user_branch_access_TenantId",
                schema: "identity",
                table: "user_branch_access",
                column: "TenantId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "audit_log",
                schema: "infra");

            migrationBuilder.DropTable(
                name: "company_subscriptions",
                schema: "subscriptions");

            migrationBuilder.DropTable(
                name: "plan_prices",
                schema: "subscriptions");

            migrationBuilder.DropTable(
                name: "refresh_tokens",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "user_branch_access",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "plans",
                schema: "subscriptions");

            migrationBuilder.DropIndex(
                name: "IX_users_Email",
                schema: "identity",
                table: "users");

            migrationBuilder.DropIndex(
                name: "IX_users_Username",
                schema: "identity",
                table: "users");

            migrationBuilder.DropCheckConstraint(
                name: "CK_users_email_or_username",
                schema: "identity",
                table: "users");

            migrationBuilder.DropIndex(
                name: "IX_roles_TenantId_Name",
                schema: "identity",
                table: "roles");

            migrationBuilder.DropIndex(
                name: "IX_role_permissions_RoleId_Permission",
                schema: "identity",
                table: "role_permissions");

            migrationBuilder.DropIndex(
                name: "IX_company_modules_TenantId_ModuleKey",
                schema: "module_registry",
                table: "company_modules");

            migrationBuilder.DropIndex(
                name: "IX_companies_Status",
                schema: "tenancy",
                table: "companies");

            migrationBuilder.DropIndex(
                name: "IX_branches_TenantId_Code",
                schema: "tenancy",
                table: "branches");

            migrationBuilder.DropColumn(
                name: "Phone",
                schema: "identity",
                table: "users");

            migrationBuilder.DropColumn(
                name: "PreferredLanguage",
                schema: "identity",
                table: "users");

            migrationBuilder.DropColumn(
                name: "Status",
                schema: "identity",
                table: "users");

            migrationBuilder.DropColumn(
                name: "Username",
                schema: "identity",
                table: "users");

            migrationBuilder.DropColumn(
                name: "AllBranches",
                schema: "identity",
                table: "user_company_memberships");

            migrationBuilder.DropColumn(
                name: "PinFailedAttempts",
                schema: "identity",
                table: "user_company_memberships");

            migrationBuilder.DropColumn(
                name: "PinHash",
                schema: "identity",
                table: "user_company_memberships");

            migrationBuilder.DropColumn(
                name: "PinLockedUntil",
                schema: "identity",
                table: "user_company_memberships");

            migrationBuilder.DropColumn(
                name: "SystemRole",
                schema: "identity",
                table: "roles");

            migrationBuilder.DropColumn(
                name: "Country",
                schema: "tenancy",
                table: "companies");

            migrationBuilder.DropColumn(
                name: "CreatedByUserId",
                schema: "tenancy",
                table: "companies");

            migrationBuilder.DropColumn(
                name: "Currency",
                schema: "tenancy",
                table: "companies");

            migrationBuilder.DropColumn(
                name: "SuspensionReason",
                schema: "tenancy",
                table: "companies");

            migrationBuilder.DropColumn(
                name: "TaxRegistrationNo",
                schema: "tenancy",
                table: "companies");

            migrationBuilder.DropColumn(
                name: "Timezone",
                schema: "tenancy",
                table: "companies");

            migrationBuilder.DropColumn(
                name: "Address",
                schema: "tenancy",
                table: "branches");

            migrationBuilder.DropColumn(
                name: "Phone",
                schema: "tenancy",
                table: "branches");

            migrationBuilder.DropColumn(
                name: "Status",
                schema: "tenancy",
                table: "branches");

            migrationBuilder.DropColumn(
                name: "IsPlatformAdmin",
                schema: "identity",
                table: "users");

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                schema: "identity",
                table: "users",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.RenameColumn(
                name: "FullName",
                schema: "identity",
                table: "users",
                newName: "DisplayName");

            migrationBuilder.DropColumn(
                name: "TaxMode",
                schema: "tenancy",
                table: "companies");

            migrationBuilder.AddColumn<string>(
                name: "Plan",
                schema: "tenancy",
                table: "companies",
                type: "character varying(16)",
                maxLength: 16,
                nullable: false,
                defaultValue: "Free");

            migrationBuilder.AlterColumn<string>(
                name: "PasswordHash",
                schema: "identity",
                table: "users",
                type: "character varying(512)",
                maxLength: 512,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "character varying(512)",
                oldMaxLength: 512,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Email",
                schema: "identity",
                table: "users",
                type: "character varying(256)",
                maxLength: 256,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "character varying(256)",
                oldMaxLength: 256,
                oldNullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsSystem",
                schema: "identity",
                table: "roles",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "MinimumPlan",
                schema: "module_registry",
                table: "module_definitions",
                type: "character varying(16)",
                maxLength: 16,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AlterColumn<string>(
                name: "Code",
                schema: "tenancy",
                table: "branches",
                type: "character varying(32)",
                maxLength: 32,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(16)",
                oldMaxLength: 16);

            migrationBuilder.UpdateData(
                schema: "module_registry",
                table: "module_definitions",
                keyColumn: "Key",
                keyValue: "crm",
                column: "MinimumPlan",
                value: "Free");

            migrationBuilder.UpdateData(
                schema: "module_registry",
                table: "module_definitions",
                keyColumn: "Key",
                keyValue: "gym",
                column: "MinimumPlan",
                value: "Free");

            migrationBuilder.UpdateData(
                schema: "module_registry",
                table: "module_definitions",
                keyColumn: "Key",
                keyValue: "laundry",
                column: "MinimumPlan",
                value: "Free");

            migrationBuilder.UpdateData(
                schema: "module_registry",
                table: "module_definitions",
                keyColumn: "Key",
                keyValue: "restaurant",
                column: "MinimumPlan",
                value: "Free");

            migrationBuilder.UpdateData(
                schema: "module_registry",
                table: "module_definitions",
                keyColumn: "Key",
                keyValue: "supermarket",
                column: "MinimumPlan",
                value: "Free");

            migrationBuilder.UpdateData(
                schema: "module_registry",
                table: "module_definitions",
                keyColumn: "Key",
                keyValue: "van-sales",
                column: "MinimumPlan",
                value: "Free");

            migrationBuilder.UpdateData(
                schema: "module_registry",
                table: "module_definitions",
                keyColumn: "Key",
                keyValue: "waiter",
                column: "MinimumPlan",
                value: "Free");

            migrationBuilder.CreateIndex(
                name: "IX_users_Email",
                schema: "identity",
                table: "users",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_roles_TenantId_Name",
                schema: "identity",
                table: "roles",
                columns: new[] { "TenantId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_role_permissions_RoleId_Permission",
                schema: "identity",
                table: "role_permissions",
                columns: new[] { "RoleId", "Permission" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_company_modules_TenantId_ModuleKey",
                schema: "module_registry",
                table: "company_modules",
                columns: new[] { "TenantId", "ModuleKey" },
                unique: true);
        }
    }
}
