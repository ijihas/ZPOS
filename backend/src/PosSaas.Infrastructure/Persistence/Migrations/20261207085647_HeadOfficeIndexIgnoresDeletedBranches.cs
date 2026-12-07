using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PosSaas.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class HeadOfficeIndexIgnoresDeletedBranches : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_branches_single_head_office",
                schema: "tenancy",
                table: "branches");

            migrationBuilder.CreateIndex(
                name: "IX_branches_single_head_office",
                schema: "tenancy",
                table: "branches",
                column: "TenantId",
                unique: true,
                filter: "\"IsHeadOffice\" AND NOT \"IsDeleted\"");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_branches_single_head_office",
                schema: "tenancy",
                table: "branches");

            migrationBuilder.CreateIndex(
                name: "IX_branches_single_head_office",
                schema: "tenancy",
                table: "branches",
                column: "TenantId",
                unique: true,
                filter: "\"IsHeadOffice\"");
        }
    }
}
