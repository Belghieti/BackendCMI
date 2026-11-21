using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CMIBills.MerchantConfiguration.Migrations
{
    /// <inheritdoc />
    public partial class Updated_Actor_25072509424238 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "name",
                table: "Actors",
                newName: "Name");

            migrationBuilder.RenameColumn(
                name: "description",
                table: "Actors",
                newName: "Description");

            migrationBuilder.RenameColumn(
                name: "code",
                table: "Actors",
                newName: "Code");

            migrationBuilder.RenameColumn(
                name: "is_active",
                table: "Actors",
                newName: "IsActive");

            migrationBuilder.RenameColumn(
                name: "actor_type_id",
                table: "Actors",
                newName: "ActorTypeId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Name",
                table: "Actors",
                newName: "name");

            migrationBuilder.RenameColumn(
                name: "Description",
                table: "Actors",
                newName: "description");

            migrationBuilder.RenameColumn(
                name: "Code",
                table: "Actors",
                newName: "code");

            migrationBuilder.RenameColumn(
                name: "IsActive",
                table: "Actors",
                newName: "is_active");

            migrationBuilder.RenameColumn(
                name: "ActorTypeId",
                table: "Actors",
                newName: "actor_type_id");
        }
    }
}
