using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CMIBills.MerchantConfiguration.Migrations
{
    /// <inheritdoc />
    public partial class Updated_TerminalBrand_25072508582840 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DeleterId",
                table: "TerminalBrands");

            migrationBuilder.DropColumn(
                name: "DeletionTime",
                table: "TerminalBrands");

            migrationBuilder.DropColumn(
                name: "ExtraProperties",
                table: "TerminalBrands");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                table: "TerminalBrands");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "DeleterId",
                table: "TerminalBrands",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DeletionTime",
                table: "TerminalBrands",
                type: "timestamp without time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ExtraProperties",
                table: "TerminalBrands",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                table: "TerminalBrands",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }
    }
}
