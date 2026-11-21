using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.MerchantConfiguration.Services.Dtos.Operators
{
    public class OperatorWithActorUpdateDto
    {
        // Actor properties
        public string Name { get; set; }
        public string Code { get; set; }
        public string Description { get; set; }
        public bool IsActive { get; set; }

        // Operator-specific properties
        public string ContactEmail { get; set; }
        public string ContactPhone { get; set; }
        public Guid OperatorTypeId { get; set; }
        public string GovernmentLicense { get; set; }
        public string RegulatoryBody { get; set; }
        public string OperatingLicense { get; set; }
        public DateTime LicenseExpiryDate { get; set; }
        public string CompanySize { get; set; }
        public string Industry { get; set; }
        public string Website { get; set; }
        public int EmployeeCount { get; set; }
        public Guid? ParentCompanyId { get; set; }
        public string MerchantCode { get; set; }
        public string ConcurrencyStamp { get; set; }
    }
}
