using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CMIBills.MerchantConfiguration.Migrations.PostgreSQL
{
    /// <inheritdoc />
    public partial class AddActorMenuLineAndMenuLinePaymentModeCode : Migration
    {
        // NOTE: EF scaffolded this migration against a stale/incomplete DbContext model snapshot (the
        // repo's MerchantConfigurationDbContextModelSnapshot lags several already-shipped features, e.g.
        // FatouratiSystemKeys, UserActorAssignments, Billers flags, PointsOfServices token TTLs,
        // ActorPaymentMethods.SupportedFlows and Forms/FormLines enum-as-string). Those already exist in
        // the database, so this migration is TRIMMED to contain ONLY the two changes this feature owns:
        //   1. MenuLines.PaymentModeCode (nullable, mode gate for menu lines)
        //   2. the ActorMenuLines table (sparse per-actor menu-visibility overrides)
        // The "Terminals" table is intentionally NOT touched: it is owned by POSAuthentication and mapped
        // read-only here (TerminalHierarchyRef is excluded from migrations).

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PaymentModeCode",
                table: "MenuLines",
                type: "character varying(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ActorMenuLines",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ExtraProperties = table.Column<string>(type: "text", nullable: false),
                    ConcurrencyStamp = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    CreationTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uuid", nullable: true),
                    LastModificationTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    DeleterId = table.Column<Guid>(type: "uuid", nullable: true),
                    DeletionTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: true),
                    ActorId = table.Column<Guid>(type: "uuid", nullable: false),
                    MenuLineId = table.Column<int>(type: "integer", nullable: false),
                    IsEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    ActorType = table.Column<int>(type: "integer", nullable: false),
                    ActorTypeId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ActorMenuLines", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ActorMenuLines_ActorId_MenuLineId",
                table: "ActorMenuLines",
                columns: new[] { "ActorId", "MenuLineId" },
                unique: true,
                filter: "\"IsDeleted\" = false");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ActorMenuLines");

            migrationBuilder.DropColumn(
                name: "PaymentModeCode",
                table: "MenuLines");
        }
    }
}
