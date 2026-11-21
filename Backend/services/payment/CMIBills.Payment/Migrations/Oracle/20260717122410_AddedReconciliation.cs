using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CMIBills.Payment.Migrations.Oracle
{
    /// <inheritdoc />
    public partial class AddedReconciliation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<decimal>(
                name: "RefundedAmount",
                table: "Refunds",
                type: "DECIMAL(18, 2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "DECIMAL(18,2)");

            migrationBuilder.AlterColumn<string>(
                name: "FatouratiTransactionRef",
                table: "Refunds",
                type: "NVARCHAR2(450)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "NVARCHAR2(2000)");

            migrationBuilder.AlterColumn<decimal>(
                name: "TotalAmount",
                table: "Payments",
                type: "DECIMAL(18, 2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "DECIMAL(18,2)");

            migrationBuilder.AlterColumn<string>(
                name: "ExternalRef",
                table: "Payments",
                type: "NVARCHAR2(450)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "NVARCHAR2(2000)",
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "TransactionFee",
                table: "PaymentMethods",
                type: "DECIMAL(18, 2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "DECIMAL(18,2)");

            migrationBuilder.AlterColumn<decimal>(
                name: "MinAmount",
                table: "PaymentMethods",
                type: "DECIMAL(18, 2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "DECIMAL(18,2)");

            migrationBuilder.AlterColumn<decimal>(
                name: "MaxAmount",
                table: "PaymentMethods",
                type: "DECIMAL(18, 2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "DECIMAL(18,2)");

            migrationBuilder.AlterColumn<decimal>(
                name: "FeesOverride",
                table: "ActorPaymentMethods",
                type: "DECIMAL(18, 2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "DECIMAL(18,2)");

            migrationBuilder.CreateTable(
                name: "ReconciliationBatches",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    ReceivedAt = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    BusinessDate = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    ClientBatchRef = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    State = table.Column<string>(type: "NVARCHAR2(450)", nullable: false),
                    Total = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Processed = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Accepted = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Rejected = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    CompletedAt = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    ExtraProperties = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    ConcurrencyStamp = table.Column<string>(type: "NVARCHAR2(40)", maxLength: 40, nullable: false),
                    CreationTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    CreatorId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    LastModificationTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "NUMBER(1)", nullable: false, defaultValue: false),
                    DeleterId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    DeletionTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReconciliationBatches", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ReconciliationItems",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    BatchId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    FatouratiTransactionNumber = table.Column<string>(type: "NVARCHAR2(450)", nullable: false),
                    StatutTx = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    Reason = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    Amount = table.Column<decimal>(type: "DECIMAL(18, 2)", nullable: true),
                    TransactionDate = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    PaymentSystemTransactionNumber = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    ExtraData = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    Accepted = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    PreviousStatus = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    NewStatus = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    ErrorMessage = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    ProcessedAt = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    Attempts = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    ExtraProperties = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    ConcurrencyStamp = table.Column<string>(type: "NVARCHAR2(40)", maxLength: 40, nullable: false),
                    CreationTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    CreatorId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    LastModificationTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "NUMBER(1)", nullable: false, defaultValue: false),
                    DeleterId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    DeletionTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReconciliationItems", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Refunds_FatouratiTransactionRef",
                table: "Refunds",
                column: "FatouratiTransactionRef",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Payments_ExternalRef",
                table: "Payments",
                column: "ExternalRef");

            migrationBuilder.CreateIndex(
                name: "IX_ReconciliationBatches_BusinessDate",
                table: "ReconciliationBatches",
                column: "BusinessDate");

            migrationBuilder.CreateIndex(
                name: "IX_ReconciliationBatches_ReceivedAt",
                table: "ReconciliationBatches",
                column: "ReceivedAt");

            migrationBuilder.CreateIndex(
                name: "IX_ReconciliationBatches_State",
                table: "ReconciliationBatches",
                column: "State");

            migrationBuilder.CreateIndex(
                name: "IX_ReconciliationItems_BatchId",
                table: "ReconciliationItems",
                column: "BatchId");

            migrationBuilder.CreateIndex(
                name: "IX_ReconciliationItems_FatouratiTransactionNumber",
                table: "ReconciliationItems",
                column: "FatouratiTransactionNumber");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ReconciliationBatches");

            migrationBuilder.DropTable(
                name: "ReconciliationItems");

            migrationBuilder.DropIndex(
                name: "IX_Refunds_FatouratiTransactionRef",
                table: "Refunds");

            migrationBuilder.DropIndex(
                name: "IX_Payments_ExternalRef",
                table: "Payments");

            migrationBuilder.AlterColumn<decimal>(
                name: "RefundedAmount",
                table: "Refunds",
                type: "DECIMAL(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "DECIMAL(18, 2)");

            migrationBuilder.AlterColumn<string>(
                name: "FatouratiTransactionRef",
                table: "Refunds",
                type: "NVARCHAR2(2000)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "NVARCHAR2(450)");

            migrationBuilder.AlterColumn<decimal>(
                name: "TotalAmount",
                table: "Payments",
                type: "DECIMAL(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "DECIMAL(18, 2)");

            migrationBuilder.AlterColumn<string>(
                name: "ExternalRef",
                table: "Payments",
                type: "NVARCHAR2(2000)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "NVARCHAR2(450)",
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "TransactionFee",
                table: "PaymentMethods",
                type: "DECIMAL(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "DECIMAL(18, 2)");

            migrationBuilder.AlterColumn<decimal>(
                name: "MinAmount",
                table: "PaymentMethods",
                type: "DECIMAL(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "DECIMAL(18, 2)");

            migrationBuilder.AlterColumn<decimal>(
                name: "MaxAmount",
                table: "PaymentMethods",
                type: "DECIMAL(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "DECIMAL(18, 2)");

            migrationBuilder.AlterColumn<decimal>(
                name: "FeesOverride",
                table: "ActorPaymentMethods",
                type: "DECIMAL(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "DECIMAL(18, 2)");
        }
    }
}
