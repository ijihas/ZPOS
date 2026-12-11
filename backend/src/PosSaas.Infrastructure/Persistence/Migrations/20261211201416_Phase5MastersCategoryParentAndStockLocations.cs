using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PosSaas.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Phase5MastersCategoryParentAndStockLocations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                schema: "inventory",
                table: "categories",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ParentId",
                schema: "inventory",
                table: "categories",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "stock_locations",
                schema: "inventory",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: false),
                    Type = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_stock_locations", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_categories_ParentId",
                schema: "inventory",
                table: "categories",
                column: "ParentId");

            migrationBuilder.CreateIndex(
                name: "IX_stock_locations_TenantId",
                schema: "inventory",
                table: "stock_locations",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_stock_locations_TenantId_BranchId_Name",
                schema: "inventory",
                table: "stock_locations",
                columns: new[] { "TenantId", "BranchId", "Name" },
                unique: true,
                filter: "NOT \"IsDeleted\"");

            migrationBuilder.CreateIndex(
                name: "IX_stock_locations_TenantId_Code",
                schema: "inventory",
                table: "stock_locations",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "NOT \"IsDeleted\"");

            migrationBuilder.AddForeignKey(
                name: "FK_categories_categories_ParentId",
                schema: "inventory",
                table: "categories",
                column: "ParentId",
                principalSchema: "inventory",
                principalTable: "categories",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_categories_categories_ParentId",
                schema: "inventory",
                table: "categories");

            migrationBuilder.DropTable(
                name: "stock_locations",
                schema: "inventory");

            migrationBuilder.DropIndex(
                name: "IX_categories_ParentId",
                schema: "inventory",
                table: "categories");

            migrationBuilder.DropColumn(
                name: "IsActive",
                schema: "inventory",
                table: "categories");

            migrationBuilder.DropColumn(
                name: "ParentId",
                schema: "inventory",
                table: "categories");
        }
    }
}
