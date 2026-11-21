using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CMIBills.MerchantConfiguration.Migrations
{
    /// <inheritdoc />
    public partial class Updated_ActorType_25072509442821 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "label",
                table: "ActorTypes",
                newName: "Label");

            migrationBuilder.RenameColumn(
                name: "description",
                table: "ActorTypes",
                newName: "Description");

            migrationBuilder.RenameColumn(
                name: "code",
                table: "ActorTypes",
                newName: "Code");

            migrationBuilder.RenameColumn(
                name: "is_active",
                table: "ActorTypes",
                newName: "IsActive");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Label",
                table: "ActorTypes",
                newName: "label");

            migrationBuilder.RenameColumn(
                name: "Description",
                table: "ActorTypes",
                newName: "description");

            migrationBuilder.RenameColumn(
                name: "Code",
                table: "ActorTypes",
                newName: "code");

            migrationBuilder.RenameColumn(
                name: "IsActive",
                table: "ActorTypes",
                newName: "is_active");
        }
    }
}
