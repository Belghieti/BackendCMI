using System;
using System.Collections.Generic;

using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Entities;

namespace CMIBills.MerchantConfiguration.Operators
{
    public abstract class OperatorDtoBase : FullAuditedEntityDto<Guid>, IHasConcurrencyStamp
    {
        public Guid ActorId { get; set; }
        public string ContactEmail { get; set; } = null!;
        public string ContactPhone { get; set; } = null!;
        public Guid OperatorTypeId { get; set; }
        public string GovernmentLicense { get; set; } = null!;
        public string RegulatoryBody { get; set; } = null!;
        public string OperatingLicense { get; set; } = null!;
        public DateTime LicenseExpiryDate { get; set; }
        public string CompanySize { get; set; } = null!;
        public string Industry { get; set; } = null!;
        public string Website { get; set; } = null!;
        public int EmployeeCount { get; set; }
        public Guid ParentCompanyId { get; set; }

        public string ConcurrencyStamp { get; set; } = null!;

    }
}