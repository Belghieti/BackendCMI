using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CMIBills.MerchantConfiguration.Migrations
{
    /// <inheritdoc />
    public partial class Updated_PdvType_25072509551527 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "label",
                table: "PdvTypes",
                newName: "Label");

            migrationBuilder.RenameColumn(
                name: "description",
                table: "PdvTypes",
                newName: "Description");

            migrationBuilder.RenameColumn(
                name: "code",
                table: "PdvTypes",
                newName: "Code");

            migrationBuilder.RenameColumn(
                name: "is_active",
                table: "PdvTypes",
                newName: "IsActive");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Label",
                table: "PdvTypes",
                newName: "label");

            migrationBuilder.RenameColumn(
                name: "Description",
                table: "PdvTypes",
                newName: "description");

            migrationBuilder.RenameColumn(
                name: "Code",
                table: "PdvTypes",
                newName: "code");

            migrationBuilder.RenameColumn(
                name: "IsActive",
                table: "PdvTypes",
                newName: "is_active");
        }
    }
}
