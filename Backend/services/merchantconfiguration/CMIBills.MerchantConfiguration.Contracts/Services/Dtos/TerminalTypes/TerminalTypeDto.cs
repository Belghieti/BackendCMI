using System;
using System.Collections.Generic;

using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Entities;

namespace CMIBills.MerchantConfiguration.TerminalTypes
{
    public abstract class TerminalTypeDtoBase : AuditedEntityDto<Guid>, IHasConcurrencyStamp
    {
        public string Name { get; set; } = null!;
        public string Description { get; set; } = null!;
        public string Category { get; set; } = null!;
        public string SupportedOperations { get; set; } = null!;
        public string SecurityFeatures { get; set; } = null!;
        public string ConnectivityRequirements { get; set; } = null!;
        public string PowerRequirements { get; set; } = null!;
        public string EnvironmentalRequirements { get; set; } = null!;
        public string ComplianceStandards { get; set; } = null!;
        public bool IsActive { get; set; }

        public string ConcurrencyStamp { get; set; } = null!;

    }
}