using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;

namespace CMIBills.MerchantConfiguration.Services.Dtos.Operators
{
    public class GetOperatorsWithActorInput : PagedAndSortedResultRequestDto
    {
        public string? FilterText { get; set; }
        public string? Name { get; set; }
        public string? Code { get; set; }
        public string? Description { get; set; }
        public bool? IsActive { get; set; }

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
        public string?  MerchantCode {  get; set; }

        public GetOperatorsWithActorInput()
        {

        }
    }
}
