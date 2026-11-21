using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CMIBills.MerchantConfiguration.Migrations
{
    /// <inheritdoc />
    public partial class Updated_PointsOfService_25072509584494 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "timezone",
                table: "PointsOfServices",
                newName: "Timezone");

            migrationBuilder.RenameColumn(
                name: "longitude",
                table: "PointsOfServices",
                newName: "Longitude");

            migrationBuilder.RenameColumn(
                name: "latitude",
                table: "PointsOfServices",
                newName: "Latitude");

            migrationBuilder.RenameColumn(
                name: "pdv_type_id",
                table: "PointsOfServices",
                newName: "PdvTypeId");

            migrationBuilder.RenameColumn(
                name: "operating_hours",
                table: "PointsOfServices",
                newName: "OperatingHours");

            migrationBuilder.RenameColumn(
                name: "next_maintenance_date",
                table: "PointsOfServices",
                newName: "NextMaintenanceDate");

            migrationBuilder.RenameColumn(
                name: "max_monthly_limit",
                table: "PointsOfServices",
                newName: "MaxMonthlyLimit");

            migrationBuilder.RenameColumn(
                name: "max_daily_limit",
                table: "PointsOfServices",
                newName: "MaxDailyLimit");

            migrationBuilder.RenameColumn(
                name: "maintenance_schedule",
                table: "PointsOfServices",
                newName: "MaintenanceSchedule");

            migrationBuilder.RenameColumn(
                name: "last_maintenance_date",
                table: "PointsOfServices",
                newName: "LastMaintenanceDate");

            migrationBuilder.RenameColumn(
                name: "geofence_radius",
                table: "PointsOfServices",
                newName: "GeofenceRadius");

            migrationBuilder.RenameColumn(
                name: "current_monthly_volume",
                table: "PointsOfServices",
                newName: "CurrentMonthlyVolume");

            migrationBuilder.RenameColumn(
                name: "current_daily_volume",
                table: "PointsOfServices",
                newName: "CurrentDailyVolume");

            migrationBuilder.RenameColumn(
                name: "actor_id",
                table: "PointsOfServices",
                newName: "ActorId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Timezone",
                table: "PointsOfServices",
                newName: "timezone");

            migrationBuilder.RenameColumn(
                name: "Longitude",
                table: "PointsOfServices",
                newName: "longitude");

            migrationBuilder.RenameColumn(
                name: "Latitude",
                table: "PointsOfServices",
                newName: "latitude");

            migrationBuilder.RenameColumn(
                name: "PdvTypeId",
                table: "PointsOfServices",
                newName: "pdv_type_id");

            migrationBuilder.RenameColumn(
                name: "OperatingHours",
                table: "PointsOfServices",
                newName: "operating_hours");

            migrationBuilder.RenameColumn(
                name: "NextMaintenanceDate",
                table: "PointsOfServices",
                newName: "next_maintenance_date");

            migrationBuilder.RenameColumn(
                name: "MaxMonthlyLimit",
                table: "PointsOfServices",
                newName: "max_monthly_limit");

            migrationBuilder.RenameColumn(
                name: "MaxDailyLimit",
                table: "PointsOfServices",
                newName: "max_daily_limit");

            migrationBuilder.RenameColumn(
                name: "MaintenanceSchedule",
                table: "PointsOfServices",
                newName: "maintenance_schedule");

            migrationBuilder.RenameColumn(
                name: "LastMaintenanceDate",
                table: "PointsOfServices",
                newName: "last_maintenance_date");

            migrationBuilder.RenameColumn(
                name: "GeofenceRadius",
                table: "PointsOfServices",
                newName: "geofence_radius");

            migrationBuilder.RenameColumn(
                name: "CurrentMonthlyVolume",
                table: "PointsOfServices",
                newName: "current_monthly_volume");

            migrationBuilder.RenameColumn(
                name: "CurrentDailyVolume",
                table: "PointsOfServices",
                newName: "current_daily_volume");

            migrationBuilder.RenameColumn(
                name: "ActorId",
                table: "PointsOfServices",
                newName: "actor_id");
        }
    }
}
