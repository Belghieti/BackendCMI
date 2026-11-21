using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CMIBills.POSAuthentication.Migrations.Oracle
{
    /// <inheritdoc />
    public partial class AddTerminalIsSoftPos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsSoftPos",
                table: "Terminals",
                type: "NUMBER(1)",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsSoftPos",
                table: "Terminals");
        }
    }
}
