using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PosSaas.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddVoucherSeriesAndFinancialYears : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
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
                    IsClosed = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_financial_years", x => x.Id);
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

            migrationBuilder.CreateIndex(
                name: "IX_branches_tenant_code",
                schema: "tenancy",
                table: "branches",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "\"Code\" IS NOT NULL AND \"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_financial_years_single_active",
                schema: "tenancy",
                table: "financial_years",
                column: "TenantId",
                unique: true,
                filter: "\"IsActive\" = true AND \"IsClosed\" = false AND \"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_financial_years_tenant_dates",
                schema: "tenancy",
                table: "financial_years",
                columns: new[] { "TenantId", "StartDate", "EndDate" },
                unique: true,
                filter: "\"IsDeleted\" = false");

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
                name: "voucher_number_reservations",
                schema: "tenancy");

            migrationBuilder.DropTable(
                name: "voucher_series",
                schema: "tenancy");

            migrationBuilder.DropTable(
                name: "financial_years",
                schema: "tenancy");

            migrationBuilder.DropIndex(
                name: "IX_branches_tenant_code",
                schema: "tenancy",
                table: "branches");
        }
    }
}
