using System;
using System.Collections.Generic;

using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Entities;

namespace CMIBills.MerchantConfiguration.TerminalOperatingSystems
{
    public abstract class TerminalOperatingSystemDtoBase : AuditedEntityDto<Guid>, IHasConcurrencyStamp
    {
        public string Name { get; set; } = null!;
        public string Version { get; set; } = null!;
        public string Vendor { get; set; } = null!;
        public DateTime ReleaseDate { get; set; }
        public DateTime SupportEndDate { get; set; }
        public string Architecture { get; set; } = null!;
        public int MinimumRam { get; set; }
        public int MinimumStorage { get; set; }
        public string SecurityLevel { get; set; } = null!;
        public string UpdateFrequency { get; set; } = null!;
        public bool IsActive { get; set; }
        public string LicenseType { get; set; } = null!;

        public string ConcurrencyStamp { get; set; } = null!;

    }
}