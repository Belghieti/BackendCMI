using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CMIBills.MerchantConfiguration.Migrations
{
    /// <inheritdoc />
    public partial class Updated_OperatorType_25072509535486 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "label",
                table: "OperatorTypes",
                newName: "Label");

            migrationBuilder.RenameColumn(
                name: "description",
                table: "OperatorTypes",
                newName: "Description");

            migrationBuilder.RenameColumn(
                name: "code",
                table: "OperatorTypes",
                newName: "Code");

            migrationBuilder.RenameColumn(
                name: "is_active",
                table: "OperatorTypes",
                newName: "IsActive");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Label",
                table: "OperatorTypes",
                newName: "label");

            migrationBuilder.RenameColumn(
                name: "Description",
                table: "OperatorTypes",
                newName: "description");

            migrationBuilder.RenameColumn(
                name: "Code",
                table: "OperatorTypes",
                newName: "code");

            migrationBuilder.RenameColumn(
                name: "IsActive",
                table: "OperatorTypes",
                newName: "is_active");
        }
    }
}
