using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CMIBills.ThemeManagement.Migrations.PostgreSQL
{
    /// <inheritdoc />
    public partial class UpdateCreditorTheme : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CreditorThemes",
                columns: table => new
                {
                    Id = table.Column<string>(type: "text", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreditorId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    CreditorName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    CreditorShortName = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    LogoUrl = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                    PrimaryColor = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: false),
                    SecondaryColor = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: false),
                    AccentColor = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: false),
                    BackgroundColor = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: false),
                    SurfaceColor = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: false),
                    TextColor = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: false),
                    TextSecondaryColor = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: false),
                    BorderColor = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: false),
                    SuccessColor = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: false),
                    WarningColor = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: false),
                    ErrorColor = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: false),
                    InfoColor = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: false),
                    FontFamilyPrimary = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    FontFamilySecondary = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    FontSizeTitle = table.Column<int>(type: "integer", nullable: false),
                    FontSizeSubtitle = table.Column<int>(type: "integer", nullable: false),
                    FontSizeBody = table.Column<int>(type: "integer", nullable: false),
                    FontSizeCaption = table.Column<int>(type: "integer", nullable: false),
                    FontWeightBold = table.Column<int>(type: "integer", nullable: false),
                    FontWeightMedium = table.Column<int>(type: "integer", nullable: false),
                    FontWeightRegular = table.Column<int>(type: "integer", nullable: false),
                    LineHeightTitle = table.Column<double>(type: "double precision", nullable: false),
                    LineHeightBody = table.Column<double>(type: "double precision", nullable: false),
                    ButtonRadius = table.Column<int>(type: "integer", nullable: false),
                    CardRadius = table.Column<int>(type: "integer", nullable: false),
                    BorderWidth = table.Column<int>(type: "integer", nullable: false),
                    ShadowElevation = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    AnimationDuration = table.Column<int>(type: "integer", nullable: false),
                    FocusRingColor = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: false),
                    ShowLogoOnScreen = table.Column<bool>(type: "boolean", nullable: false),
                    ShowLogoOnTicket = table.Column<bool>(type: "boolean", nullable: false),
                    LogoPosition = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    LogoSize = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    ThemeMode = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    CompactLayout = table.Column<bool>(type: "boolean", nullable: false),
                    ShowCreditorName = table.Column<bool>(type: "boolean", nullable: false),
                    ShowAmountHighlight = table.Column<bool>(type: "boolean", nullable: false),
                    EnableAnimations = table.Column<bool>(type: "boolean", nullable: false),
                    PaymentButtonStyle = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    Version = table.Column<string>(type: "text", nullable: false),
                    ExtraProperties = table.Column<string>(type: "text", nullable: false),
                    ConcurrencyStamp = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    CreationTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uuid", nullable: true),
                    LastModificationTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    DeleterId = table.Column<Guid>(type: "uuid", nullable: true),
                    DeletionTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CreditorThemes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "theme2_EventInbox",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ExtraProperties = table.Column<string>(type: "text", nullable: false),
                    MessageId = table.Column<string>(type: "text", nullable: false),
                    EventName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    EventData = table.Column<byte[]>(type: "bytea", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    Processed = table.Column<bool>(type: "boolean", nullable: false),
                    ProcessedTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_theme2_EventInbox", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "theme2_EventOutbox",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ExtraProperties = table.Column<string>(type: "text", nullable: false),
                    EventName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    EventData = table.Column<byte[]>(type: "bytea", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_theme2_EventOutbox", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CreditorThemes_CreditorId",
                table: "CreditorThemes",
                column: "CreditorId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CreditorThemes_IsActive",
                table: "CreditorThemes",
                column: "IsActive");

            migrationBuilder.CreateIndex(
                name: "IX_theme2_EventInbox_MessageId",
                table: "theme2_EventInbox",
                column: "MessageId");

            migrationBuilder.CreateIndex(
                name: "IX_theme2_EventInbox_Processed_CreationTime",
                table: "theme2_EventInbox",
                columns: new[] { "Processed", "CreationTime" });

            migrationBuilder.CreateIndex(
                name: "IX_theme2_EventOutbox_CreationTime",
                table: "theme2_EventOutbox",
                column: "CreationTime");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CreditorThemes");

            migrationBuilder.DropTable(
                name: "theme2_EventInbox");

            migrationBuilder.DropTable(
                name: "theme2_EventOutbox");
        }
    }
}
