using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PosSaas.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCompanyOnboardingFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "LogoUrl",
                schema: "tenancy",
                table: "companies",
                type: "text",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(1024)",
                oldMaxLength: 1024,
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AddressLine1",
                schema: "tenancy",
                table: "companies",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AddressLine2",
                schema: "tenancy",
                table: "companies",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BaseCurrency",
                schema: "tenancy",
                table: "companies",
                type: "character varying(3)",
                maxLength: 3,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "City",
                schema: "tenancy",
                table: "companies",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ContactPerson",
                schema: "tenancy",
                table: "companies",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CountryCode",
                schema: "tenancy",
                table: "companies",
                type: "character varying(2)",
                maxLength: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "DefaultTaxRate",
                schema: "tenancy",
                table: "companies",
                type: "numeric",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EmailAddress",
                schema: "tenancy",
                table: "companies",
                type: "character varying(320)",
                maxLength: 320,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MobileNumber",
                schema: "tenancy",
                table: "companies",
                type: "character varying(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PostalCode",
                schema: "tenancy",
                table: "companies",
                type: "character varying(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "StateRegion",
                schema: "tenancy",
                table: "companies",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "TaxInclusivePricing",
                schema: "tenancy",
                table: "companies",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "TaxRegistrationNumber",
                schema: "tenancy",
                table: "companies",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TaxType",
                schema: "tenancy",
                table: "companies",
                type: "character varying(16)",
                maxLength: 16,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Website",
                schema: "tenancy",
                table: "companies",
                type: "character varying(2048)",
                maxLength: 2048,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "WhatsAppNumber",
                schema: "tenancy",
                table: "companies",
                type: "character varying(32)",
                maxLength: 32,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AddressLine1",
                schema: "tenancy",
                table: "companies");

            migrationBuilder.DropColumn(
                name: "AddressLine2",
                schema: "tenancy",
                table: "companies");

            migrationBuilder.DropColumn(
                name: "BaseCurrency",
                schema: "tenancy",
                table: "companies");

            migrationBuilder.DropColumn(
                name: "City",
                schema: "tenancy",
                table: "companies");

            migrationBuilder.DropColumn(
                name: "ContactPerson",
                schema: "tenancy",
                table: "companies");

            migrationBuilder.DropColumn(
                name: "CountryCode",
                schema: "tenancy",
                table: "companies");

            migrationBuilder.DropColumn(
                name: "DefaultTaxRate",
                schema: "tenancy",
                table: "companies");

            migrationBuilder.DropColumn(
                name: "EmailAddress",
                schema: "tenancy",
                table: "companies");

            migrationBuilder.DropColumn(
                name: "MobileNumber",
                schema: "tenancy",
                table: "companies");

            migrationBuilder.DropColumn(
                name: "PostalCode",
                schema: "tenancy",
                table: "companies");

            migrationBuilder.DropColumn(
                name: "StateRegion",
                schema: "tenancy",
                table: "companies");

            migrationBuilder.DropColumn(
                name: "TaxInclusivePricing",
                schema: "tenancy",
                table: "companies");

            migrationBuilder.DropColumn(
                name: "TaxRegistrationNumber",
                schema: "tenancy",
                table: "companies");

            migrationBuilder.DropColumn(
                name: "TaxType",
                schema: "tenancy",
                table: "companies");

            migrationBuilder.DropColumn(
                name: "Website",
                schema: "tenancy",
                table: "companies");

            migrationBuilder.DropColumn(
                name: "WhatsAppNumber",
                schema: "tenancy",
                table: "companies");

            migrationBuilder.AlterColumn<string>(
                name: "LogoUrl",
                schema: "tenancy",
                table: "companies",
                type: "character varying(1024)",
                maxLength: 1024,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);
        }
    }
}
