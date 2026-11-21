using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CMIBills.MerchantConfiguration.Migrations.PostgreSQL
{
    /// <inheritdoc />
    public partial class UpdatedPDV4 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AccessTokenTtlMinutes",
                table: "PointsOfServices",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "RefreshTokenTtlMinutes",
                table: "PointsOfServices",
                type: "integer",
                nullable: true);

        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

            migrationBuilder.DropColumn(
                name: "AccessTokenTtlMinutes",
                table: "PointsOfServices");

            migrationBuilder.DropColumn(
                name: "RefreshTokenTtlMinutes",
                table: "PointsOfServices");

        }
    }
}
