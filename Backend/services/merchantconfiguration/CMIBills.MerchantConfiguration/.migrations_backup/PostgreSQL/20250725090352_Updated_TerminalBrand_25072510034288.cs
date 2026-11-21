using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CMIBills.MerchantConfiguration.Migrations
{
    /// <inheritdoc />
    public partial class Updated_TerminalBrand_25072510034288 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "website",
                table: "TerminalBrands",
                newName: "Website");

            migrationBuilder.RenameColumn(
                name: "name",
                table: "TerminalBrands",
                newName: "Name");

            migrationBuilder.RenameColumn(
                name: "manufacturer",
                table: "TerminalBrands",
                newName: "Manufacturer");

            migrationBuilder.RenameColumn(
                name: "country",
                table: "TerminalBrands",
                newName: "Country");

            migrationBuilder.RenameColumn(
                name: "warranty_period",
                table: "TerminalBrands",
                newName: "WarrantyPeriod");

            migrationBuilder.RenameColumn(
                name: "support_phone",
                table: "TerminalBrands",
                newName: "SupportPhone");

            migrationBuilder.RenameColumn(
                name: "support_email",
                table: "TerminalBrands",
                newName: "SupportEmail");

            migrationBuilder.RenameColumn(
                name: "is_active",
                table: "TerminalBrands",
                newName: "IsActive");

            migrationBuilder.RenameColumn(
                name: "certification_level",
                table: "TerminalBrands",
                newName: "CertificationLevel");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Website",
                table: "TerminalBrands",
                newName: "website");

            migrationBuilder.RenameColumn(
                name: "Name",
                table: "TerminalBrands",
                newName: "name");

            migrationBuilder.RenameColumn(
                name: "Manufacturer",
                table: "TerminalBrands",
                newName: "manufacturer");

            migrationBuilder.RenameColumn(
                name: "Country",
                table: "TerminalBrands",
                newName: "country");

            migrationBuilder.RenameColumn(
                name: "WarrantyPeriod",
                table: "TerminalBrands",
                newName: "warranty_period");

            migrationBuilder.RenameColumn(
                name: "SupportPhone",
                table: "TerminalBrands",
                newName: "support_phone");

            migrationBuilder.RenameColumn(
                name: "SupportEmail",
                table: "TerminalBrands",
                newName: "support_email");

            migrationBuilder.RenameColumn(
                name: "IsActive",
                table: "TerminalBrands",
                newName: "is_active");

            migrationBuilder.RenameColumn(
                name: "CertificationLevel",
                table: "TerminalBrands",
                newName: "certification_level");
        }
    }
}
