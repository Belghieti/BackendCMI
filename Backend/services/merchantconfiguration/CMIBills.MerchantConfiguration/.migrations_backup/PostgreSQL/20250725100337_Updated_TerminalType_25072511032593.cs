using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CMIBills.MerchantConfiguration.Migrations
{
    /// <inheritdoc />
    public partial class Updated_TerminalType_25072511032593 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "name",
                table: "TerminalTypes",
                newName: "Name");

            migrationBuilder.RenameColumn(
                name: "description",
                table: "TerminalTypes",
                newName: "Description");

            migrationBuilder.RenameColumn(
                name: "category",
                table: "TerminalTypes",
                newName: "Category");

            migrationBuilder.RenameColumn(
                name: "supported_operations",
                table: "TerminalTypes",
                newName: "SupportedOperations");

            migrationBuilder.RenameColumn(
                name: "security_features",
                table: "TerminalTypes",
                newName: "SecurityFeatures");

            migrationBuilder.RenameColumn(
                name: "power_requirements",
                table: "TerminalTypes",
                newName: "PowerRequirements");

            migrationBuilder.RenameColumn(
                name: "is_active",
                table: "TerminalTypes",
                newName: "IsActive");

            migrationBuilder.RenameColumn(
                name: "environmental_requirements",
                table: "TerminalTypes",
                newName: "EnvironmentalRequirements");

            migrationBuilder.RenameColumn(
                name: "connectivity_requirements",
                table: "TerminalTypes",
                newName: "ConnectivityRequirements");

            migrationBuilder.RenameColumn(
                name: "compliance_standards",
                table: "TerminalTypes",
                newName: "ComplianceStandards");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Name",
                table: "TerminalTypes",
                newName: "name");

            migrationBuilder.RenameColumn(
                name: "Description",
                table: "TerminalTypes",
                newName: "description");

            migrationBuilder.RenameColumn(
                name: "Category",
                table: "TerminalTypes",
                newName: "category");

            migrationBuilder.RenameColumn(
                name: "SupportedOperations",
                table: "TerminalTypes",
                newName: "supported_operations");

            migrationBuilder.RenameColumn(
                name: "SecurityFeatures",
                table: "TerminalTypes",
                newName: "security_features");

            migrationBuilder.RenameColumn(
                name: "PowerRequirements",
                table: "TerminalTypes",
                newName: "power_requirements");

            migrationBuilder.RenameColumn(
                name: "IsActive",
                table: "TerminalTypes",
                newName: "is_active");

            migrationBuilder.RenameColumn(
                name: "EnvironmentalRequirements",
                table: "TerminalTypes",
                newName: "environmental_requirements");

            migrationBuilder.RenameColumn(
                name: "ConnectivityRequirements",
                table: "TerminalTypes",
                newName: "connectivity_requirements");

            migrationBuilder.RenameColumn(
                name: "ComplianceStandards",
                table: "TerminalTypes",
                newName: "compliance_standards");
        }
    }
}
