using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CMIBills.Payment.Migrations
{
    /// <inheritdoc />
    public partial class Updated_Payment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ActorId",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "BillId",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "BillerId",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "CashierId",
                table: "Payments");

            migrationBuilder.RenameColumn(
                name: "TokenRef",
                table: "Payments",
                newName: "TransactionRef");

            migrationBuilder.RenameColumn(
                name: "Store",
                table: "Payments",
                newName: "TerminalRef");

            migrationBuilder.RenameColumn(
                name: "QrCode",
                table: "Payments",
                newName: "PaymentChannel");

            migrationBuilder.RenameColumn(
                name: "PdvCode",
                table: "Payments",
                newName: "OperatorCode");

            migrationBuilder.RenameColumn(
                name: "MerchantCode",
                table: "Payments",
                newName: "ExternalRef");

            migrationBuilder.AlterColumn<Guid>(
                name: "TerminalId",
                table: "Payments",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "TransactionRef",
                table: "Payments",
                newName: "TokenRef");

            migrationBuilder.RenameColumn(
                name: "TerminalRef",
                table: "Payments",
                newName: "Store");

            migrationBuilder.RenameColumn(
                name: "PaymentChannel",
                table: "Payments",
                newName: "QrCode");

            migrationBuilder.RenameColumn(
                name: "OperatorCode",
                table: "Payments",
                newName: "PdvCode");

            migrationBuilder.RenameColumn(
                name: "ExternalRef",
                table: "Payments",
                newName: "MerchantCode");

            migrationBuilder.AlterColumn<Guid>(
                name: "TerminalId",
                table: "Payments",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ActorId",
                table: "Payments",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BillId",
                table: "Payments",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "BillerId",
                table: "Payments",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<string>(
                name: "CashierId",
                table: "Payments",
                type: "text",
                nullable: true);
        }
    }
}
