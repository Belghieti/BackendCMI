using Volo.Abp.Application.Dtos;
using System;

namespace CMIBills.MerchantConfiguration.Operators
{
    public abstract class GetOperatorsInputBase : PagedAndSortedResultRequestDto
    {
        public string? FilterText { get; set; }

        public Guid? ActorId { get; set; }
        public string? ContactEmail { get; set; }
        public string? ContactPhone { get; set; }
        public Guid? OperatorTypeId { get; set; }
        public string? GovernmentLicense { get; set; }
        public string? RegulatoryBody { get; set; }
        public string? OperatingLicense { get; set; }
        public DateTime? LicenseExpiryDateMin { get; set; }
        public DateTime? LicenseExpiryDateMax { get; set; }
        public string? CompanySize { get; set; }
        public string? Industry { get; set; }
        public string? Website { get; set; }
        public int? EmployeeCountMin { get; set; }
        public int? EmployeeCountMax { get; set; }
        public Guid? ParentCompanyId { get; set; }

        public GetOperatorsInputBase()
        {

        }
    }
}