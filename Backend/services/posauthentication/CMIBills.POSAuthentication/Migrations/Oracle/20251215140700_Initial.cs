using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CMIBills.POSAuthentication.Migrations.Oracle
{
    /// <inheritdoc />
    public partial class Initial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AuthChallenges",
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
                    TerminalId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ChallengeType = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    ChallengeData = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    ResponseData = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    Status = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    ConcurrencyStamp = table.Column<string>(type: "NVARCHAR2(40)", maxLength: 40, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuthChallenges", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "posauth_EventInbox",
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
                    table.PrimaryKey("PK_posauth_EventInbox", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "posauth_EventOutbox",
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
                    table.PrimaryKey("PK_posauth_EventOutbox", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Terminals",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ExternalTerminalId = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    BillGroupId = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    PushModeActive = table.Column<bool>(type: "NUMBER(1)", nullable: false, defaultValue: false),
                    ExtractiveModeActive = table.Column<bool>(type: "NUMBER(1)", nullable: false, defaultValue: false),
                    DeclarativeModeActive = table.Column<bool>(type: "NUMBER(1)", nullable: false, defaultValue: false),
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
                    ActorId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    PdvId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TerminalBrandId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TerminalModelId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TerminalOsId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TerminalTypeId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TerminalCapacityId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TerminalStatusId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    SerialNumber = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: false),
                    MacAddress = table.Column<string>(type: "NVARCHAR2(17)", maxLength: 17, nullable: true),
                    IpAddress = table.Column<string>(type: "NVARCHAR2(45)", maxLength: 45, nullable: true),
                    InstallationDate = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    LastActivity = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    BatteryLevel = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    SignalStrength = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Temperature = table.Column<double>(type: "BINARY_DOUBLE", nullable: false),
                    Uptime = table.Column<long>(type: "NUMBER(19)", nullable: false),
                    LastRebootTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    ConfigurationHash = table.Column<string>(type: "NVARCHAR2(64)", maxLength: 64, nullable: true),
                    Imprint = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    PublicKey = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    ParentActorId = table.Column<Guid>(type: "RAW(16)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Terminals", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_posauth_EventInbox_MessageId",
                table: "posauth_EventInbox",
                column: "MessageId");

            migrationBuilder.CreateIndex(
                name: "IX_posauth_EventInbox_Processed_CreationTime",
                table: "posauth_EventInbox",
                columns: new[] { "Processed", "CreationTime" });

            migrationBuilder.CreateIndex(
                name: "IX_posauth_EventOutbox_CreationTime",
                table: "posauth_EventOutbox",
                column: "CreationTime");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AuthChallenges");

            migrationBuilder.DropTable(
                name: "posauth_EventInbox");

            migrationBuilder.DropTable(
                name: "posauth_EventOutbox");

            migrationBuilder.DropTable(
                name: "Terminals");
        }
    }
}
