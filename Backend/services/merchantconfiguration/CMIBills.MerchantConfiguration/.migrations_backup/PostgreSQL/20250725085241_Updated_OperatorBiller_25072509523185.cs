using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CMIBills.MerchantConfiguration.Migrations
{
    /// <inheritdoc />
    public partial class Updated_OperatorBiller_25072509523185 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "start_date",
                table: "OperatorBillers",
                newName: "StartDate");

            migrationBuilder.RenameColumn(
                name: "relationship_type",
                table: "OperatorBillers",
                newName: "RelationshipType");

            migrationBuilder.RenameColumn(
                name: "operator_id",
                table: "OperatorBillers",
                newName: "OperatorId");

            migrationBuilder.RenameColumn(
                name: "is_active",
                table: "OperatorBillers",
                newName: "IsActive");

            migrationBuilder.RenameColumn(
                name: "end_date",
                table: "OperatorBillers",
                newName: "EndDate");

            migrationBuilder.RenameColumn(
                name: "biller_id",
                table: "OperatorBillers",
                newName: "BillerId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "StartDate",
                table: "OperatorBillers",
                newName: "start_date");

            migrationBuilder.RenameColumn(
                name: "RelationshipType",
                table: "OperatorBillers",
                newName: "relationship_type");

            migrationBuilder.RenameColumn(
                name: "OperatorId",
                table: "OperatorBillers",
                newName: "operator_id");

            migrationBuilder.RenameColumn(
                name: "IsActive",
                table: "OperatorBillers",
                newName: "is_active");

            migrationBuilder.RenameColumn(
                name: "EndDate",
                table: "OperatorBillers",
                newName: "end_date");

            migrationBuilder.RenameColumn(
                name: "BillerId",
                table: "OperatorBillers",
                newName: "biller_id");
        }
    }
}
