using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CMIBills.ThemeManagement.Migrations.Oracle
{
    /// <inheritdoc />
    public partial class Initial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CreditorThemes",
                columns: table => new
                {
                    Id = table.Column<string>(type: "NVARCHAR2(450)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    CreditorId = table.Column<string>(type: "NVARCHAR2(128)", maxLength: 128, nullable: false),
                    CreditorName = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: false),
                    CreditorShortName = table.Column<string>(type: "NVARCHAR2(64)", maxLength: 64, nullable: false),
                    LogoUrl = table.Column<string>(type: "NCLOB", maxLength: 2048, nullable: true),
                    PrimaryColor = table.Column<string>(type: "NVARCHAR2(7)", maxLength: 7, nullable: false),
                    SecondaryColor = table.Column<string>(type: "NVARCHAR2(7)", maxLength: 7, nullable: false),
                    AccentColor = table.Column<string>(type: "NVARCHAR2(7)", maxLength: 7, nullable: false),
                    BackgroundColor = table.Column<string>(type: "NVARCHAR2(7)", maxLength: 7, nullable: false),
                    SurfaceColor = table.Column<string>(type: "NVARCHAR2(7)", maxLength: 7, nullable: false),
                    TextColor = table.Column<string>(type: "NVARCHAR2(7)", maxLength: 7, nullable: false),
                    TextSecondaryColor = table.Column<string>(type: "NVARCHAR2(7)", maxLength: 7, nullable: false),
                    BorderColor = table.Column<string>(type: "NVARCHAR2(7)", maxLength: 7, nullable: false),
                    SuccessColor = table.Column<string>(type: "NVARCHAR2(7)", maxLength: 7, nullable: false),
                    WarningColor = table.Column<string>(type: "NVARCHAR2(7)", maxLength: 7, nullable: false),
                    ErrorColor = table.Column<string>(type: "NVARCHAR2(7)", maxLength: 7, nullable: false),
                    InfoColor = table.Column<string>(type: "NVARCHAR2(7)", maxLength: 7, nullable: false),
                    FontFamilyPrimary = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: false),
                    FontFamilySecondary = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: false),
                    FontSizeTitle = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    FontSizeSubtitle = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    FontSizeBody = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    FontSizeCaption = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    FontWeightBold = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    FontWeightMedium = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    FontWeightRegular = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    LineHeightTitle = table.Column<double>(type: "BINARY_DOUBLE", nullable: false),
                    LineHeightBody = table.Column<double>(type: "BINARY_DOUBLE", nullable: false),
                    ButtonRadius = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    CardRadius = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    BorderWidth = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    ShadowElevation = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: false),
                    AnimationDuration = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    FocusRingColor = table.Column<string>(type: "NVARCHAR2(7)", maxLength: 7, nullable: false),
                    ShowLogoOnScreen = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    ShowLogoOnTicket = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    LogoPosition = table.Column<string>(type: "NVARCHAR2(32)", maxLength: 32, nullable: false),
                    LogoSize = table.Column<string>(type: "NVARCHAR2(32)", maxLength: 32, nullable: false),
                    ThemeMode = table.Column<string>(type: "NVARCHAR2(32)", maxLength: 32, nullable: false),
                    CompactLayout = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    ShowCreditorName = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    ShowAmountHighlight = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    EnableAnimations = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    PaymentButtonStyle = table.Column<string>(type: "NVARCHAR2(32)", maxLength: 32, nullable: false),
                    IsActive = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    Version = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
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
                    table.PrimaryKey("PK_CreditorThemes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "theme2_EventInbox",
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
                    table.PrimaryKey("PK_theme2_EventInbox", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "theme2_EventOutbox",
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
