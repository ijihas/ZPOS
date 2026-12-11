using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PosSaas.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddFiscalYearMaster : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_financial_years_single_active",
                schema: "tenancy",
                table: "financial_years");

            migrationBuilder.AddColumn<bool>(
                name: "IsDefault",
                schema: "tenancy",
                table: "financial_years",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "UpdatedByUserId",
                schema: "tenancy",
                table: "financial_years",
                type: "uuid",
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE "tenancy"."financial_years" AS fiscal_year
                SET "IsDefault" = true
                WHERE fiscal_year."Id" IN (
                    SELECT DISTINCT ON ("TenantId") "Id"
                    FROM "tenancy"."financial_years"
                    WHERE "IsActive" = true
                      AND "IsClosed" = false
                      AND "IsDeleted" = false
                    ORDER BY "TenantId", "StartDate" DESC, "CreatedAt" DESC
                );
                """);

            migrationBuilder.CreateIndex(
                name: "IX_financial_years_single_default",
                schema: "tenancy",
                table: "financial_years",
                column: "TenantId",
                unique: true,
                filter: "\"IsDefault\" = true AND \"IsDeleted\" = false");

            migrationBuilder.AddCheckConstraint(
                name: "CK_financial_years_date_range",
                schema: "tenancy",
                table: "financial_years",
                sql: "\"EndDate\" >= \"StartDate\"");

            migrationBuilder.AddCheckConstraint(
                name: "CK_financial_years_default_active",
                schema: "tenancy",
                table: "financial_years",
                sql: "NOT \"IsDefault\" OR (\"IsActive\" AND NOT \"IsClosed\")");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_financial_years_single_default",
                schema: "tenancy",
                table: "financial_years");

            migrationBuilder.DropCheckConstraint(
                name: "CK_financial_years_date_range",
                schema: "tenancy",
                table: "financial_years");

            migrationBuilder.DropCheckConstraint(
                name: "CK_financial_years_default_active",
                schema: "tenancy",
                table: "financial_years");

            migrationBuilder.DropColumn(
                name: "IsDefault",
                schema: "tenancy",
                table: "financial_years");

            migrationBuilder.DropColumn(
                name: "UpdatedByUserId",
                schema: "tenancy",
                table: "financial_years");

            migrationBuilder.CreateIndex(
                name: "IX_financial_years_single_active",
                schema: "tenancy",
                table: "financial_years",
                column: "TenantId",
                unique: true,
                filter: "\"IsActive\" = true AND \"IsClosed\" = false AND \"IsDeleted\" = false");
        }
    }
}
