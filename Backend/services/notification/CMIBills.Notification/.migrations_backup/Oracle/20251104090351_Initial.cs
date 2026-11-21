using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CMIBills.Notification.Migrations.Oracle
{
    /// <inheritdoc />
    public partial class Initial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "notif_EventInbox",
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
                    table.PrimaryKey("PK_notif_EventInbox", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "notif_EventOutbox",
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
                    table.PrimaryKey("PK_notif_EventOutbox", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "UserNotificationSettings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    UserId = table.Column<string>(type: "NVARCHAR2(128)", maxLength: 128, nullable: false),
                    NtfyUri = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: false),
                    IsActive = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    CreatorId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    LastModificationTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "RAW(16)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserNotificationSettings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "NotificationAcks",
                columns: table => new
                {
                    AckId = table.Column<string>(type: "NVARCHAR2(128)", maxLength: 128, nullable: false),
                    Status = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    MobileStatus = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Title = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: false),
                    Message = table.Column<string>(type: "NCLOB", maxLength: 10000, nullable: false),
                    ImageUrl = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    ExternalLink = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    UserId = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: false),
                    ErrorMessage = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    ErrorCode = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    ExpiresAt = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    IsExpired = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    UserSettingsId = table.Column<Guid>(type: "RAW(16)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NotificationAcks", x => x.AckId);
                    table.ForeignKey(
                        name: "FK_NotificationAcks_UserNotificationSettings_UserSettingsId",
                        column: x => x.UserSettingsId,
                        principalTable: "UserNotificationSettings",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_notif_EventInbox_MessageId",
                table: "notif_EventInbox",
                column: "MessageId");

            migrationBuilder.CreateIndex(
                name: "IX_notif_EventInbox_Processed_CreationTime",
                table: "notif_EventInbox",
                columns: new[] { "Processed", "CreationTime" });

            migrationBuilder.CreateIndex(
                name: "IX_notif_EventOutbox_CreationTime",
                table: "notif_EventOutbox",
                column: "CreationTime");

            migrationBuilder.CreateIndex(
                name: "IX_NotificationAcks_CreatedAt",
                table: "NotificationAcks",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_NotificationAcks_ExpiresAt",
                table: "NotificationAcks",
                column: "ExpiresAt");

            migrationBuilder.CreateIndex(
                name: "IX_NotificationAcks_IsExpired",
                table: "NotificationAcks",
                column: "IsExpired");

            migrationBuilder.CreateIndex(
                name: "IX_NotificationAcks_Status",
                table: "NotificationAcks",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_NotificationAcks_UserId",
                table: "NotificationAcks",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_NotificationAcks_UserSettingsId",
                table: "NotificationAcks",
                column: "UserSettingsId");

            migrationBuilder.CreateIndex(
                name: "IX_UserNotificationSettings_UserId",
                table: "UserNotificationSettings",
                column: "UserId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "notif_EventInbox");

            migrationBuilder.DropTable(
                name: "notif_EventOutbox");

            migrationBuilder.DropTable(
                name: "NotificationAcks");

            migrationBuilder.DropTable(
                name: "UserNotificationSettings");
        }
    }
}
