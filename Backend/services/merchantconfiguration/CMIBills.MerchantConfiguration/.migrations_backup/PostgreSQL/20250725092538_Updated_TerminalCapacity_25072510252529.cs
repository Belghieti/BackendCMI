using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CMIBills.MerchantConfiguration.Migrations
{
    /// <inheritdoc />
    public partial class Updated_TerminalCapacity_25072510252529 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "unit",
                table: "TerminalCapacities",
                newName: "Unit");

            migrationBuilder.RenameColumn(
                name: "name",
                table: "TerminalCapacities",
                newName: "Name");

            migrationBuilder.RenameColumn(
                name: "description",
                table: "TerminalCapacities",
                newName: "Description");

            migrationBuilder.RenameColumn(
                name: "measurement_method",
                table: "TerminalCapacities",
                newName: "MeasurementMethod");

            migrationBuilder.RenameColumn(
                name: "max_value",
                table: "TerminalCapacities",
                newName: "MaxValue");

            migrationBuilder.RenameColumn(
                name: "is_active",
                table: "TerminalCapacities",
                newName: "IsActive");

            migrationBuilder.RenameColumn(
                name: "capacity_type",
                table: "TerminalCapacities",
                newName: "CapacityType");

            migrationBuilder.RenameColumn(
                name: "benchmark_value",
                table: "TerminalCapacities",
                newName: "BenchmarkValue");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Unit",
                table: "TerminalCapacities",
                newName: "unit");

            migrationBuilder.RenameColumn(
                name: "Name",
                table: "TerminalCapacities",
                newName: "name");

            migrationBuilder.RenameColumn(
                name: "Description",
                table: "TerminalCapacities",
                newName: "description");

            migrationBuilder.RenameColumn(
                name: "MeasurementMethod",
                table: "TerminalCapacities",
                newName: "measurement_method");

            migrationBuilder.RenameColumn(
                name: "MaxValue",
                table: "TerminalCapacities",
                newName: "max_value");

            migrationBuilder.RenameColumn(
                name: "IsActive",
                table: "TerminalCapacities",
                newName: "is_active");

            migrationBuilder.RenameColumn(
                name: "CapacityType",
                table: "TerminalCapacities",
                newName: "capacity_type");

            migrationBuilder.RenameColumn(
                name: "BenchmarkValue",
                table: "TerminalCapacities",
                newName: "benchmark_value");
        }
    }
}
