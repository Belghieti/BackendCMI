using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.MerchantConfiguration.Services.Dtos.Operators
{
    public class OperatorInfoDto
    {
        public string Id { get; set; }
        public string TenantId { get; set; }

        // Actor Information
        public string ActorId { get; set; }
        public string ActorName { get; set; }
        public string ActorCode { get; set; }
        public string ActorDescription { get; set; }
        public bool ActorIsActive { get; set; }

        // Actor Type Information  
        public string ActorTypeId { get; set; }
        public string ActorTypeCode { get; set; }
        public string ActorTypeLabel { get; set; }
        public string ActorTypeDescription { get; set; }
        public bool ActorTypeIsActive { get; set; }

        // Operator Information
        public string ContactEmail { get; set; }
        public string ContactPhone { get; set; }
        public string OperatorTypeId { get; set; }
        public string GovernmentLicense { get; set; }
        public string RegulatoryBody { get; set; }
        public string OperatingLicense { get; set; }
        public DateTime LicenseExpiryDate { get; set; }
        public string CompanySize { get; set; }
        public string Industry { get; set; }
        public string Website { get; set; }
        public int EmployeeCount { get; set; }
        public string ParentCompanyId { get; set; }
        public string MerchantCode { get; set; }
    }
}
