using System.Collections.Generic;
using CMIBills.Payment.Services.Dtos.HttpCommunications.Fatourati;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CMIBills.Payment.Migrations
{
    /// <inheritdoc />
    public partial class UpdatedPayment3 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<List<ImpayeParam>>(
                name: "Articles",
                table: "Payments",
                type: "jsonb",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CodeReconciliation",
                table: "Payments",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsTotal",
                table: "Payments",
                type: "boolean",
                nullable: true,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "RefReglement",
                table: "Payments",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Articles",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "CodeReconciliation",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "IsTotal",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "RefReglement",
                table: "Payments");
        }
    }
}
