using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CMIBills.MerchantConfiguration.Migrations.Oracle
{
    /// <inheritdoc />
    public partial class AddFatouratiSystemKeys : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "FatouratiSystemKeys",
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
                    AquereurID = table.Column<string>(type: "NVARCHAR2(8)", maxLength: 8, nullable: false),
                    TypeCanal = table.Column<string>(type: "NVARCHAR2(4)", maxLength: 4, nullable: false),
                    ModeID = table.Column<string>(type: "NVARCHAR2(4)", maxLength: 4, nullable: false),
                    Label = table.Column<string>(type: "NVARCHAR2(128)", maxLength: 128, nullable: true),
                    EncryptedSecretKey = table.Column<string>(type: "NCLOB", maxLength: 2048, nullable: false),
                    IsActive = table.Column<bool>(type: "NUMBER(1)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FatouratiSystemKeys", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FatouratiSystemKeys_TenantId_AquereurID_TypeCanal_ModeID",
                table: "FatouratiSystemKeys",
                columns: new[] { "TenantId", "AquereurID", "TypeCanal", "ModeID" },
                unique: true,
                filter: "\"TenantId\" IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FatouratiSystemKeys");
        }
    }
}
