using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CMIBills.MerchantConfiguration.Migrations
{
    /// <inheritdoc />
    public partial class Updated_Biller_25072509501521 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "bank_branch",
                table: "Billers");

            migrationBuilder.DropColumn(
                name: "commission_rate",
                table: "Billers");

            migrationBuilder.DropColumn(
                name: "contract_end_date",
                table: "Billers");

            migrationBuilder.RenameColumn(
                name: "swift",
                table: "Billers",
                newName: "Swift");

            migrationBuilder.RenameColumn(
                name: "iban",
                table: "Billers",
                newName: "Iban");

            migrationBuilder.RenameColumn(
                name: "vat_number",
                table: "Billers",
                newName: "VatNumber");

            migrationBuilder.RenameColumn(
                name: "risk_level",
                table: "Billers",
                newName: "RiskLevel");

            migrationBuilder.RenameColumn(
                name: "payment_terms",
                table: "Billers",
                newName: "PaymentTerms");

            migrationBuilder.RenameColumn(
                name: "last_sync_date",
                table: "Billers",
                newName: "ContractStartDate");

            migrationBuilder.RenameColumn(
                name: "kyc_status",
                table: "Billers",
                newName: "KycStatus");

            migrationBuilder.RenameColumn(
                name: "fatourati_id",
                table: "Billers",
                newName: "FatouratiId");

            migrationBuilder.RenameColumn(
                name: "current_balance",
                table: "Billers",
                newName: "CreditLimit");

            migrationBuilder.RenameColumn(
                name: "credit_limit",
                table: "Billers",
                newName: "CommissionRate");

            migrationBuilder.RenameColumn(
                name: "contract_start_date",
                table: "Billers",
                newName: "ContractEndDate");

            migrationBuilder.RenameColumn(
                name: "business_type",
                table: "Billers",
                newName: "BusinessType");

            migrationBuilder.RenameColumn(
                name: "bank_name",
                table: "Billers",
                newName: "BankName");

            migrationBuilder.RenameColumn(
                name: "bank_account_number",
                table: "Billers",
                newName: "BankAccountNumber");

            migrationBuilder.RenameColumn(
                name: "actor_id",
                table: "Billers",
                newName: "ActorId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Swift",
                table: "Billers",
                newName: "swift");

            migrationBuilder.RenameColumn(
                name: "Iban",
                table: "Billers",
                newName: "iban");

            migrationBuilder.RenameColumn(
                name: "VatNumber",
                table: "Billers",
                newName: "vat_number");

            migrationBuilder.RenameColumn(
                name: "RiskLevel",
                table: "Billers",
                newName: "risk_level");

            migrationBuilder.RenameColumn(
                name: "PaymentTerms",
                table: "Billers",
                newName: "payment_terms");

            migrationBuilder.RenameColumn(
                name: "KycStatus",
                table: "Billers",
                newName: "kyc_status");

            migrationBuilder.RenameColumn(
                name: "FatouratiId",
                table: "Billers",
                newName: "fatourati_id");

            migrationBuilder.RenameColumn(
                name: "CreditLimit",
                table: "Billers",
                newName: "current_balance");

            migrationBuilder.RenameColumn(
                name: "ContractStartDate",
                table: "Billers",
                newName: "last_sync_date");

            migrationBuilder.RenameColumn(
                name: "ContractEndDate",
                table: "Billers",
                newName: "contract_start_date");

            migrationBuilder.RenameColumn(
                name: "CommissionRate",
                table: "Billers",
                newName: "credit_limit");

            migrationBuilder.RenameColumn(
                name: "BusinessType",
                table: "Billers",
                newName: "business_type");

            migrationBuilder.RenameColumn(
                name: "BankName",
                table: "Billers",
                newName: "bank_name");

            migrationBuilder.RenameColumn(
                name: "BankAccountNumber",
                table: "Billers",
                newName: "bank_account_number");

            migrationBuilder.RenameColumn(
                name: "ActorId",
                table: "Billers",
                newName: "actor_id");

            migrationBuilder.AddColumn<string>(
                name: "bank_branch",
                table: "Billers",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<decimal>(
                name: "commission_rate",
                table: "Billers",
                type: "numeric",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<DateTime>(
                name: "contract_end_date",
                table: "Billers",
                type: "timestamp without time zone",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));
        }
    }
}
