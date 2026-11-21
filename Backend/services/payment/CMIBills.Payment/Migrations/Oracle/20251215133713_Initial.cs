using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CMIBills.Payment.Migrations.Oracle
{
    /// <inheritdoc />
    public partial class Initial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ActorPaymentMethods",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    CreatorId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    LastModificationTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    ActorId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    PaymentMethodId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    IsEnabled = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    Configuration = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    FeesOverride = table.Column<decimal>(type: "DECIMAL(18, 2)", nullable: false),
                    LimitsOverride = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    SupportedPaymentFlows = table.Column<int>(type: "NUMBER(10)", nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "NVARCHAR2(40)", maxLength: 40, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ActorPaymentMethods", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "paym_EventInbox",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ExtraProperties = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    MessageId = table.Column<string>(type: "NVARCHAR2(450)", nullable: false),
                    EventName = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: false),
                    EventData = table.Column<byte[]>(type: "RAW(2000)", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    Processed = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    ProcessedTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_paym_EventInbox", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "paym_EventOutbox",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ExtraProperties = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    EventName = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: false),
                    EventData = table.Column<byte[]>(type: "RAW(2000)", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_paym_EventOutbox", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PaymentMethods",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ExtraProperties = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    ConcurrencyStamp = table.Column<string>(type: "NVARCHAR2(40)", maxLength: 40, nullable: false),
                    CreationTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    CreatorId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    LastModificationTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "NUMBER(1)", nullable: false, defaultValue: false),
                    DeleterId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    DeletionTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    Name = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Description = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    Provider = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: false),
                    IsActive = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    MinAmount = table.Column<decimal>(type: "DECIMAL(18, 2)", nullable: false),
                    MaxAmount = table.Column<decimal>(type: "DECIMAL(18, 2)", nullable: false),
                    TransactionFee = table.Column<decimal>(type: "DECIMAL(18, 2)", nullable: false),
                    SupportedCurrencies = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    RequiredFields = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    Configuration = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    ApiEndpoint = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: false),
                    TestMode = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    Priority = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    IconUrl = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaymentMethods", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Payments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Store = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    PdvCode = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    CashierId = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    QrCode = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    SerialNumber = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    OrderId = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    CreancierId = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    CreanceId = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    MerchantCode = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    RefReglement = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    CodeReconciliation = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    IsTotal = table.Column<bool>(type: "NUMBER(1)", nullable: true, defaultValue: true),
                    Articles = table.Column<string>(type: "CLOB", nullable: true, defaultValueSql: "'[]'"),
                    ExtraProperties = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    ConcurrencyStamp = table.Column<string>(type: "NVARCHAR2(40)", maxLength: 40, nullable: false),
                    CreationTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    CreatorId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    LastModificationTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "NUMBER(1)", nullable: false, defaultValue: false),
                    DeleterId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    DeletionTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    Reference = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    ExternalRef = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    PaymentStatus = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    TotalAmount = table.Column<decimal>(type: "DECIMAL(18, 2)", nullable: false),
                    Currency = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    PaymentMethod = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    PaymentMode = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    FailureReason = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    TransactionRef = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    TerminalRef = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    TerminalId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    TransactionId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    PaymentChannel = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    OperatorCode = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Payments", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Receipts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ExtraProperties = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    ConcurrencyStamp = table.Column<string>(type: "NVARCHAR2(40)", maxLength: 40, nullable: false),
                    CreationTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    CreatorId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    LastModificationTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "NUMBER(1)", nullable: false, defaultValue: false),
                    DeleterId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    DeletionTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    TransactionId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ReceiptNumber = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: false),
                    Template = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: false),
                    Data = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    Format = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: false),
                    PrintedAt = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    ReprintedAt = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    IsPrinted = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    ReprintCount = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    QrCode = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    DigitalCopy = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    EmailSent = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    SmsSent = table.Column<bool>(type: "NUMBER(1)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Receipts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Refunds",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    CreatorId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    LastModificationTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "NUMBER(1)", nullable: false, defaultValue: false),
                    DeleterId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    DeletionTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    RefundReference = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    FatouratiTransactionRef = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    PaymentRef = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    PaymentSystemTransactionRef = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    OrderId = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    ChannelCode = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    OperatorCode = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    SourceId = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    TokenRef = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    RefundedAmount = table.Column<decimal>(type: "DECIMAL(18, 2)", nullable: false),
                    Currency = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    Status = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    TransactionDate = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    IsIntegrityVerified = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    RefundSplit = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    Metadata = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "NVARCHAR2(40)", maxLength: 40, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Refunds", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_paym_EventInbox_MessageId",
                table: "paym_EventInbox",
                column: "MessageId");

            migrationBuilder.CreateIndex(
                name: "IX_paym_EventInbox_Processed_CreationTime",
                table: "paym_EventInbox",
                columns: new[] { "Processed", "CreationTime" });

            migrationBuilder.CreateIndex(
                name: "IX_paym_EventOutbox_CreationTime",
                table: "paym_EventOutbox",
                column: "CreationTime");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ActorPaymentMethods");

            migrationBuilder.DropTable(
                name: "paym_EventInbox");

            migrationBuilder.DropTable(
                name: "paym_EventOutbox");

            migrationBuilder.DropTable(
                name: "PaymentMethods");

            migrationBuilder.DropTable(
                name: "Payments");

            migrationBuilder.DropTable(
                name: "Receipts");

            migrationBuilder.DropTable(
                name: "Refunds");
        }
    }
}
