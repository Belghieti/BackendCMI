using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CMIBills.MerchantConfiguration.Migrations
{
    /// <inheritdoc />
    public partial class Updated_Operator : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "website",
                table: "Operators",
                newName: "Website");

            migrationBuilder.RenameColumn(
                name: "industry",
                table: "Operators",
                newName: "Industry");

            migrationBuilder.RenameColumn(
                name: "regulatory_body",
                table: "Operators",
                newName: "RegulatoryBody");

            migrationBuilder.RenameColumn(
                name: "parent_company_id",
                table: "Operators",
                newName: "ParentCompanyId");

            migrationBuilder.RenameColumn(
                name: "operator_type_id",
                table: "Operators",
                newName: "OperatorTypeId");

            migrationBuilder.RenameColumn(
                name: "operating_license",
                table: "Operators",
                newName: "OperatingLicense");

            migrationBuilder.RenameColumn(
                name: "license_expiry_date",
                table: "Operators",
                newName: "LicenseExpiryDate");

            migrationBuilder.RenameColumn(
                name: "government_license",
                table: "Operators",
                newName: "GovernmentLicense");

            migrationBuilder.RenameColumn(
                name: "employee_count",
                table: "Operators",
                newName: "EmployeeCount");

            migrationBuilder.RenameColumn(
                name: "contact_phone",
                table: "Operators",
                newName: "ContactPhone");

            migrationBuilder.RenameColumn(
                name: "contact_email",
                table: "Operators",
                newName: "ContactEmail");

            migrationBuilder.RenameColumn(
                name: "company_size",
                table: "Operators",
                newName: "CompanySize");

            migrationBuilder.RenameColumn(
                name: "actor_id",
                table: "Operators",
                newName: "ActorId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Website",
                table: "Operators",
                newName: "website");

            migrationBuilder.RenameColumn(
                name: "Industry",
                table: "Operators",
                newName: "industry");

            migrationBuilder.RenameColumn(
                name: "RegulatoryBody",
                table: "Operators",
                newName: "regulatory_body");

            migrationBuilder.RenameColumn(
                name: "ParentCompanyId",
                table: "Operators",
                newName: "parent_company_id");

            migrationBuilder.RenameColumn(
                name: "OperatorTypeId",
                table: "Operators",
                newName: "operator_type_id");

            migrationBuilder.RenameColumn(
                name: "OperatingLicense",
                table: "Operators",
                newName: "operating_license");

            migrationBuilder.RenameColumn(
                name: "LicenseExpiryDate",
                table: "Operators",
                newName: "license_expiry_date");

            migrationBuilder.RenameColumn(
                name: "GovernmentLicense",
                table: "Operators",
                newName: "government_license");

            migrationBuilder.RenameColumn(
                name: "EmployeeCount",
                table: "Operators",
                newName: "employee_count");

            migrationBuilder.RenameColumn(
                name: "ContactPhone",
                table: "Operators",
                newName: "contact_phone");

            migrationBuilder.RenameColumn(
                name: "ContactEmail",
                table: "Operators",
                newName: "contact_email");

            migrationBuilder.RenameColumn(
                name: "CompanySize",
                table: "Operators",
                newName: "company_size");

            migrationBuilder.RenameColumn(
                name: "ActorId",
                table: "Operators",
                newName: "actor_id");
        }
    }
}
