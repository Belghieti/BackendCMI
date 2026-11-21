using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CMIBills.Notification.Migrations
{
    /// <inheritdoc />
    public partial class AddNotificationAcks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "NotificationAcks",
                columns: table => new
                {
                    AckId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    Status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    MobileStatus = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Message = table.Column<string>(type: "character varying(10000)", maxLength: 10000, nullable: false),
                    ImageUrl = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ExternalLink = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    UserId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    ErrorMessage = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    ErrorCode = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    ExpiresAt = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    IsExpired = table.Column<bool>(type: "boolean", nullable: false),
                    UserSettingsId = table.Column<Guid>(type: "uuid", nullable: true)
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
                name: "IX_NotificationAcks_AckId",
                table: "NotificationAcks",
                column: "AckId",
                unique: true);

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
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "NotificationAcks");
        }
    }
}
