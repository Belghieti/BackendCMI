using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CMIBills.Reconciliation.Migrations.Oracle
{
    /// <inheritdoc />
    public partial class Initial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "reconc_EventInbox",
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
                    table.PrimaryKey("PK_reconc_EventInbox", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "reconc_EventOutbox",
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
                    table.PrimaryKey("PK_reconc_EventOutbox", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Reconciliations",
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
                    SourceSystem = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    BatchCode = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    ReconciliationDate = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    TotalInternalAmount = table.Column<decimal>(type: "DECIMAL(18, 2)", nullable: false),
                    TotalExternalAmount = table.Column<decimal>(type: "DECIMAL(18, 2)", nullable: false),
                    MatchedCount = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    UnmatchedCount = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Status = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Reconciliations", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_reconc_EventInbox_MessageId",
                table: "reconc_EventInbox",
                column: "MessageId");

            migrationBuilder.CreateIndex(
                name: "IX_reconc_EventInbox_Processed_CreationTime",
                table: "reconc_EventInbox",
                columns: new[] { "Processed", "CreationTime" });

            migrationBuilder.CreateIndex(
                name: "IX_reconc_EventOutbox_CreationTime",
                table: "reconc_EventOutbox",
                column: "CreationTime");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "reconc_EventInbox");

            migrationBuilder.DropTable(
                name: "reconc_EventOutbox");

            migrationBuilder.DropTable(
                name: "Reconciliations");
        }
    }
}
