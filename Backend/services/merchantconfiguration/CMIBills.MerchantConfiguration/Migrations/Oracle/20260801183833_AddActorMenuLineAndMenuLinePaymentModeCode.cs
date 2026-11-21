using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CMIBills.MerchantConfiguration.Migrations.Oracle
{
    /// <inheritdoc />
    public partial class AddActorMenuLineAndMenuLinePaymentModeCode : Migration
    {
        // Oracle mirror of the PostgreSQL migration of the same id. Owns exactly two changes:
        //   1. MenuLines.PaymentModeCode (nullable, mode gate for menu lines)
        //   2. the ActorMenuLines table (sparse per-actor menu-visibility overrides)
        // The soft-delete-aware unique index is created as an Oracle FUNCTION-BASED index (the exact
        // equivalent of the PostgreSQL filtered index `WHERE "IsDeleted" = false`): deleted rows map
        // both key expressions to NULL and are therefore excluded from the uniqueness scope.

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PaymentModeCode",
                table: "MenuLines",
                type: "NVARCHAR2(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ActorMenuLines",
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
                    ActorId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    MenuLineId = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    IsEnabled = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    ActorType = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    ActorTypeId = table.Column<Guid>(type: "RAW(16)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ActorMenuLines", x => x.Id);
                });

            migrationBuilder.Sql(
                "CREATE UNIQUE INDEX \"IX_ActorMenuLines_ActorId_MenuLineId\" ON \"ActorMenuLines\" " +
                "(CASE WHEN \"IsDeleted\" = 0 THEN \"ActorId\" END, CASE WHEN \"IsDeleted\" = 0 THEN \"MenuLineId\" END)");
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
