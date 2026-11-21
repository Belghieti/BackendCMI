using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CMIBills.Payment.Migrations.Oracle
{
    /// <inheritdoc />
    public partial class MakeReceiptQrCodeNullable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Printed TPE tickets (customer / merchant) have no QR code, and on Oracle an
            // empty string is stored as NULL — so the column must allow NULL.
            migrationBuilder.AlterColumn<string>(
                name: "QrCode",
                table: "Receipts",
                type: "NVARCHAR2(2000)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "NVARCHAR2(2000)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "QrCode",
                table: "Receipts",
                type: "NVARCHAR2(2000)",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "NVARCHAR2(2000)",
                oldNullable: true);
        }
    }
}
