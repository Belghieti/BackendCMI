using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CMIBills.MerchantConfiguration.Migrations.Oracle
{
    /// <summary>
    /// Says what a Biller row IS, and gives billers and bills a logo path (Oracle chain). Oracle twin
    /// of the dev migration of the same id.
    ///
    /// <para>
    /// <b>BillerType.</b> Extractive creditors and declarative merchants share one table and nothing
    /// distinguished them. A declarative "biller" is not a creditor — it is a shop, and its "bills"
    /// are the articles it sells. The declarative catalogue read could return a water company next to
    /// a corner store because it had no way to tell them apart.
    /// </para>
    ///
    /// <para>
    /// <b>Nullable and NOT backfilled.</b> NULL means "not yet classified", and an unclassified row
    /// keeps appearing in every read — only a row EXPLICITLY marked as the other kind is filtered
    /// out. Guessing a value for existing rows would be a guess written into the database as if it
    /// were a fact, and the first wrong guess empties somebody's catalogue. Classification is a
    /// back-office action.
    /// </para>
    ///
    /// <para>
    /// Emitted through <c>AddColumn&lt;string&gt;</c> rather than raw DDL so EF writes each provider's
    /// own type — <c>NVARCHAR2</c> here, <c>character varying</c> on PostgreSQL — and the two chains
    /// cannot drift on the column definition the way hand-written DDL lets them.
    /// </para>
    ///
    /// <para>
    /// <b>One Oracle note.</b> Oracle stores <c>''</c> AS NULL, so on this chain an empty
    /// <c>BillerType</c> and "not classified" are the same value. That is the intended reading — the
    /// filter treats blank and null identically — and it is one more reason nothing is backfilled.
    /// </para>
    ///
    /// <para>
    /// Purely additive: three nullable columns, no constraint, no backfill, no view change. Nothing
    /// reading these tables behaves differently until a row is classified.
    /// </para>
    /// </summary>
    public partial class AddBillerTypeAndLogoPaths : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "BillerType",
                table: "Billers",
                type: "NVARCHAR2(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LogoPath",
                table: "Billers",
                type: "NVARCHAR2(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LogoPath",
                table: "Bills",
                type: "NVARCHAR2(500)",
                maxLength: 500,
                nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "BillerType", table: "Billers");
            migrationBuilder.DropColumn(name: "LogoPath", table: "Billers");
            migrationBuilder.DropColumn(name: "LogoPath", table: "Bills");
        }
    }
}
