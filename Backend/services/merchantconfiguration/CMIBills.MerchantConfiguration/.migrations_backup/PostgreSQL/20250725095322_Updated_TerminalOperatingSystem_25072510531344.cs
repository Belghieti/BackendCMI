using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CMIBills.MerchantConfiguration.Migrations
{
    /// <inheritdoc />
    public partial class Updated_TerminalOperatingSystem_25072510531344 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "version",
                table: "TerminalOperatingSystems",
                newName: "Version");

            migrationBuilder.RenameColumn(
                name: "vendor",
                table: "TerminalOperatingSystems",
                newName: "Vendor");

            migrationBuilder.RenameColumn(
                name: "name",
                table: "TerminalOperatingSystems",
                newName: "Name");

            migrationBuilder.RenameColumn(
                name: "architecture",
                table: "TerminalOperatingSystems",
                newName: "Architecture");

            migrationBuilder.RenameColumn(
                name: "update_frequency",
                table: "TerminalOperatingSystems",
                newName: "UpdateFrequency");

            migrationBuilder.RenameColumn(
                name: "support_end_date",
                table: "TerminalOperatingSystems",
                newName: "SupportEndDate");

            migrationBuilder.RenameColumn(
                name: "security_level",
                table: "TerminalOperatingSystems",
                newName: "SecurityLevel");

            migrationBuilder.RenameColumn(
                name: "release_date",
                table: "TerminalOperatingSystems",
                newName: "ReleaseDate");

            migrationBuilder.RenameColumn(
                name: "minimum_storage",
                table: "TerminalOperatingSystems",
                newName: "MinimumStorage");

            migrationBuilder.RenameColumn(
                name: "minimum_ram",
                table: "TerminalOperatingSystems",
                newName: "MinimumRam");

            migrationBuilder.RenameColumn(
                name: "license_type",
                table: "TerminalOperatingSystems",
                newName: "LicenseType");

            migrationBuilder.RenameColumn(
                name: "is_active",
                table: "TerminalOperatingSystems",
                newName: "IsActive");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Version",
                table: "TerminalOperatingSystems",
                newName: "version");

            migrationBuilder.RenameColumn(
                name: "Vendor",
                table: "TerminalOperatingSystems",
                newName: "vendor");

            migrationBuilder.RenameColumn(
                name: "Name",
                table: "TerminalOperatingSystems",
                newName: "name");

            migrationBuilder.RenameColumn(
                name: "Architecture",
                table: "TerminalOperatingSystems",
                newName: "architecture");

            migrationBuilder.RenameColumn(
                name: "UpdateFrequency",
                table: "TerminalOperatingSystems",
                newName: "update_frequency");

            migrationBuilder.RenameColumn(
                name: "SupportEndDate",
                table: "TerminalOperatingSystems",
                newName: "support_end_date");

            migrationBuilder.RenameColumn(
                name: "SecurityLevel",
                table: "TerminalOperatingSystems",
                newName: "security_level");

            migrationBuilder.RenameColumn(
                name: "ReleaseDate",
                table: "TerminalOperatingSystems",
                newName: "release_date");

            migrationBuilder.RenameColumn(
                name: "MinimumStorage",
                table: "TerminalOperatingSystems",
                newName: "minimum_storage");

            migrationBuilder.RenameColumn(
                name: "MinimumRam",
                table: "TerminalOperatingSystems",
                newName: "minimum_ram");

            migrationBuilder.RenameColumn(
                name: "LicenseType",
                table: "TerminalOperatingSystems",
                newName: "license_type");

            migrationBuilder.RenameColumn(
                name: "IsActive",
                table: "TerminalOperatingSystems",
                newName: "is_active");
        }
    }
}
