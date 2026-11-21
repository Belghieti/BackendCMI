using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CMIBills.MerchantConfiguration.Migrations
{
    /// <inheritdoc />
    public partial class Updated_TerminalStatus_25072511010377 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "label",
                table: "TerminalStatuses",
                newName: "Label");

            migrationBuilder.RenameColumn(
                name: "description",
                table: "TerminalStatuses",
                newName: "Description");

            migrationBuilder.RenameColumn(
                name: "code",
                table: "TerminalStatuses",
                newName: "Code");

            migrationBuilder.RenameColumn(
                name: "is_active",
                table: "TerminalStatuses",
                newName: "IsActive");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Label",
                table: "TerminalStatuses",
                newName: "label");

            migrationBuilder.RenameColumn(
                name: "Description",
                table: "TerminalStatuses",
                newName: "description");

            migrationBuilder.RenameColumn(
                name: "Code",
                table: "TerminalStatuses",
                newName: "code");

            migrationBuilder.RenameColumn(
                name: "IsActive",
                table: "TerminalStatuses",
                newName: "is_active");
        }
    }
}
