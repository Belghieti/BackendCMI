using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CMIBills.Payment.Migrations.PostgreSQL
{
    /// <inheritdoc />
    public partial class UpdatedActorPaymentMethode : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "SupportedPaymentFlows",
                table: "ActorPaymentMethods",
                type: "integer",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SupportedPaymentFlows",
                table: "ActorPaymentMethods");

        }
    }
}
