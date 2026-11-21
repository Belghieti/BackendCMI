using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CMIBills.MerchantConfiguration.Migrations.Oracle
{
    /// <summary>
    /// The PDV's SoftPOS merchant code (Oracle chain). Oracle twin of the dev migration of the same
    /// id.
    ///
    /// <para>
    /// Emitted through <c>AddColumn&lt;string&gt;</c> rather than raw DDL, so EF writes the provider's
    /// own type - <c>NVARCHAR2(50)</c> here, <c>character varying(50)</c> on PostgreSQL - and the two
    /// chains cannot drift on the column definition the way hand-written DDL lets them.
    /// </para>
    ///
    /// <para>
    /// <b>Nullable, and no backfill.</b> NULL is meaningful: it says this point of service does not
    /// accept SoftPOS. Defaulting it to anything would silently enrol the whole fleet. Note Oracle
    /// stores <c>''</c> AS NULL, so on this chain an empty string and "not configured" are the same
    /// value - which is the intended reading, and one more reason nothing is backfilled.
    /// </para>
    /// </summary>
    public partial class AddSoftPosMerchantCodeToPointsOfServices : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "SoftPosMerchantCode",
                table: "PointsOfServices",
                type: "NVARCHAR2(50)",
                maxLength: 50,
                nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SoftPosMerchantCode",
                table: "PointsOfServices");
        }
    }
}
