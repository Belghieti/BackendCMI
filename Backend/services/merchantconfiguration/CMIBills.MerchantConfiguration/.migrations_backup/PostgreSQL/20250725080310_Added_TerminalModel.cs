using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CMIBills.MerchantConfiguration.Migrations
{
    /// <inheritdoc />
    public partial class Added_TerminalModel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TerminalModels",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uuid", nullable: true),
                    LastModificationTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "uuid", nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: true),
                    terminal_brand_id = table.Column<Guid>(type: "uuid", nullable: false),
                    model_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    model_number = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    release_date = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    end_of_life_date = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    dimensions = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    weight = table.Column<double>(type: "double precision", nullable: false),
                    display_size = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    display_type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    keypad_type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    connectivity_options = table.Column<string>(type: "text", nullable: false),
                    power_consumption = table.Column<double>(type: "double precision", nullable: false),
                    operating_temperature = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    storage_temperature = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    humidity = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    certifications = table.Column<string>(type: "text", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    ConcurrencyStamp = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TerminalModels", x => x.Id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TerminalModels");
        }
    }
}
