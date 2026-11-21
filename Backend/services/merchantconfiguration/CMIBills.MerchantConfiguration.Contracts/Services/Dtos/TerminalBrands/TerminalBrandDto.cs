using System;
using System.Collections.Generic;

using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Entities;

namespace CMIBills.MerchantConfiguration.TerminalBrands
{
    public abstract class TerminalBrandDtoBase : AuditedEntityDto<Guid>, IHasConcurrencyStamp
    {
        public string Name { get; set; } = null!;
        public string Manufacturer { get; set; } = null!;
        public string Country { get; set; } = null!;
        public string Website { get; set; } = null!;
        public string SupportEmail { get; set; } = null!;
        public string SupportPhone { get; set; } = null!;
        public bool IsActive { get; set; }
        public string CertificationLevel { get; set; } = null!;
        public int WarrantyPeriod { get; set; }

        public string ConcurrencyStamp { get; set; } = null!;

    }
}