using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CMIBills.MerchantConfiguration.Migrations
{
    /// <inheritdoc />
    public partial class Updated_ActorPaymentMethod_25072509402061 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "configuration",
                table: "ActorPaymentMethods",
                newName: "Configuration");

            migrationBuilder.RenameColumn(
                name: "payment_method_id",
                table: "ActorPaymentMethods",
                newName: "PaymentMethodId");

            migrationBuilder.RenameColumn(
                name: "limits_override",
                table: "ActorPaymentMethods",
                newName: "LimitsOverride");

            migrationBuilder.RenameColumn(
                name: "is_enabled",
                table: "ActorPaymentMethods",
                newName: "IsEnabled");

            migrationBuilder.RenameColumn(
                name: "fees_override",
                table: "ActorPaymentMethods",
                newName: "FeesOverride");

            migrationBuilder.RenameColumn(
                name: "actor_id",
                table: "ActorPaymentMethods",
                newName: "ActorId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Configuration",
                table: "ActorPaymentMethods",
                newName: "configuration");

            migrationBuilder.RenameColumn(
                name: "PaymentMethodId",
                table: "ActorPaymentMethods",
                newName: "payment_method_id");

            migrationBuilder.RenameColumn(
                name: "LimitsOverride",
                table: "ActorPaymentMethods",
                newName: "limits_override");

            migrationBuilder.RenameColumn(
                name: "IsEnabled",
                table: "ActorPaymentMethods",
                newName: "is_enabled");

            migrationBuilder.RenameColumn(
                name: "FeesOverride",
                table: "ActorPaymentMethods",
                newName: "fees_override");

            migrationBuilder.RenameColumn(
                name: "ActorId",
                table: "ActorPaymentMethods",
                newName: "actor_id");
        }
    }
}
