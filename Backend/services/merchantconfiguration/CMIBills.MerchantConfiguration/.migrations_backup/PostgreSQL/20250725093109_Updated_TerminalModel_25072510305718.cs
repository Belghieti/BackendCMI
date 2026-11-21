using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CMIBills.MerchantConfiguration.Migrations
{
    /// <inheritdoc />
    public partial class Updated_TerminalModel_25072510305718 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "weight",
                table: "TerminalModels",
                newName: "Weight");

            migrationBuilder.RenameColumn(
                name: "humidity",
                table: "TerminalModels",
                newName: "Humidity");

            migrationBuilder.RenameColumn(
                name: "dimensions",
                table: "TerminalModels",
                newName: "Dimensions");

            migrationBuilder.RenameColumn(
                name: "certifications",
                table: "TerminalModels",
                newName: "Certifications");

            migrationBuilder.RenameColumn(
                name: "terminal_brand_id",
                table: "TerminalModels",
                newName: "TerminalBrandId");

            migrationBuilder.RenameColumn(
                name: "storage_temperature",
                table: "TerminalModels",
                newName: "StorageTemperature");

            migrationBuilder.RenameColumn(
                name: "release_date",
                table: "TerminalModels",
                newName: "ReleaseDate");

            migrationBuilder.RenameColumn(
                name: "power_consumption",
                table: "TerminalModels",
                newName: "PowerConsumption");

            migrationBuilder.RenameColumn(
                name: "operating_temperature",
                table: "TerminalModels",
                newName: "OperatingTemperature");

            migrationBuilder.RenameColumn(
                name: "model_number",
                table: "TerminalModels",
                newName: "ModelNumber");

            migrationBuilder.RenameColumn(
                name: "model_name",
                table: "TerminalModels",
                newName: "ModelName");

            migrationBuilder.RenameColumn(
                name: "keypad_type",
                table: "TerminalModels",
                newName: "KeypadType");

            migrationBuilder.RenameColumn(
                name: "is_active",
                table: "TerminalModels",
                newName: "IsActive");

            migrationBuilder.RenameColumn(
                name: "end_of_life_date",
                table: "TerminalModels",
                newName: "EndOfLifeDate");

            migrationBuilder.RenameColumn(
                name: "display_type",
                table: "TerminalModels",
                newName: "DisplayType");

            migrationBuilder.RenameColumn(
                name: "display_size",
                table: "TerminalModels",
                newName: "DisplaySize");

            migrationBuilder.RenameColumn(
                name: "connectivity_options",
                table: "TerminalModels",
                newName: "ConnectivityOptions");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Weight",
                table: "TerminalModels",
                newName: "weight");

            migrationBuilder.RenameColumn(
                name: "Humidity",
                table: "TerminalModels",
                newName: "humidity");

            migrationBuilder.RenameColumn(
                name: "Dimensions",
                table: "TerminalModels",
                newName: "dimensions");

            migrationBuilder.RenameColumn(
                name: "Certifications",
                table: "TerminalModels",
                newName: "certifications");

            migrationBuilder.RenameColumn(
                name: "TerminalBrandId",
                table: "TerminalModels",
                newName: "terminal_brand_id");

            migrationBuilder.RenameColumn(
                name: "StorageTemperature",
                table: "TerminalModels",
                newName: "storage_temperature");

            migrationBuilder.RenameColumn(
                name: "ReleaseDate",
                table: "TerminalModels",
                newName: "release_date");

            migrationBuilder.RenameColumn(
                name: "PowerConsumption",
                table: "TerminalModels",
                newName: "power_consumption");

            migrationBuilder.RenameColumn(
                name: "OperatingTemperature",
                table: "TerminalModels",
                newName: "operating_temperature");

            migrationBuilder.RenameColumn(
                name: "ModelNumber",
                table: "TerminalModels",
                newName: "model_number");

            migrationBuilder.RenameColumn(
                name: "ModelName",
                table: "TerminalModels",
                newName: "model_name");

            migrationBuilder.RenameColumn(
                name: "KeypadType",
                table: "TerminalModels",
                newName: "keypad_type");

            migrationBuilder.RenameColumn(
                name: "IsActive",
                table: "TerminalModels",
                newName: "is_active");

            migrationBuilder.RenameColumn(
                name: "EndOfLifeDate",
                table: "TerminalModels",
                newName: "end_of_life_date");

            migrationBuilder.RenameColumn(
                name: "DisplayType",
                table: "TerminalModels",
                newName: "display_type");

            migrationBuilder.RenameColumn(
                name: "DisplaySize",
                table: "TerminalModels",
                newName: "display_size");

            migrationBuilder.RenameColumn(
                name: "ConnectivityOptions",
                table: "TerminalModels",
                newName: "connectivity_options");
        }
    }
}
