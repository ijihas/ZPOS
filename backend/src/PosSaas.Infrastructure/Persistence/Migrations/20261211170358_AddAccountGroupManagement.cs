using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PosSaas.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAccountGroupManagement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "NormalizedName",
                schema: "accounting",
                table: "account_groups",
                type: "character varying(128)",
                maxLength: 128,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<Guid>(
                name: "UpdatedByUserId",
                schema: "accounting",
                table: "account_groups",
                type: "uuid",
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE "accounting"."account_groups"
                SET "NormalizedName" = UPPER(TRIM("Name"));
                """);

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
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "account_group_audits",
                schema: "accounting");

            migrationBuilder.DropIndex(
                name: "IX_account_groups_company_parent",
                schema: "accounting",
                table: "account_groups");

            migrationBuilder.DropIndex(
                name: "IX_account_groups_company_parent_name",
                schema: "accounting",
                table: "account_groups");

            migrationBuilder.DropColumn(
                name: "NormalizedName",
                schema: "accounting",
                table: "account_groups");

            migrationBuilder.DropColumn(
                name: "UpdatedByUserId",
                schema: "accounting",
                table: "account_groups");
        }
    }
}
