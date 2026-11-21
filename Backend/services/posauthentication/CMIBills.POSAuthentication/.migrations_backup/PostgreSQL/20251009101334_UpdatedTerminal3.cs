using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CMIBills.POSAuthentication.Migrations
{
    /// <inheritdoc />
    public partial class UpdatedTerminal3 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "DeclarativeModeActive",
                table: "Terminals",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "ExtractiveModeActive",
                table: "Terminals",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "PushModeActive",
                table: "Terminals",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DeclarativeModeActive",
                table: "Terminals");

            migrationBuilder.DropColumn(
                name: "ExtractiveModeActive",
                table: "Terminals");

            migrationBuilder.DropColumn(
                name: "PushModeActive",
                table: "Terminals");
        }
    }
}
