using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PosSaas.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTaxMaster : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "taxes");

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
                name: "tax_calculation_rows",
                schema: "taxes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TaxRateVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    RowNumber = table.Column<int>(type: "integer", nullable: false),
                    ComponentName = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Type = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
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
                        name: "FK_tax_calculation_rows_tax_rate_versions_TaxRateVersionId",
                        column: x => x.TaxRateVersionId,
                        principalSchema: "taxes",
                        principalTable: "tax_rate_versions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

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
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "tax_calculation_rows",
                schema: "taxes");

            migrationBuilder.DropTable(
                name: "tax_category_mappings",
                schema: "taxes");

            migrationBuilder.DropTable(
                name: "tax_rate_versions",
                schema: "taxes");

            migrationBuilder.DropTable(
                name: "tax_categories",
                schema: "taxes");

            migrationBuilder.DropTable(
                name: "tax_masters",
                schema: "taxes");
        }
    }
}
