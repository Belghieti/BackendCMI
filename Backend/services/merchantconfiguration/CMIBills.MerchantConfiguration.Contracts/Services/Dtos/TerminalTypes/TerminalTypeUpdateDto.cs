using System;
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;
using Volo.Abp.Domain.Entities;

namespace CMIBills.MerchantConfiguration.TerminalTypes
{
    public abstract class TerminalTypeUpdateDtoBase : IHasConcurrencyStamp
    {
        [Required]
        [StringLength(TerminalTypeConsts.NameMaxLength)]
        public string Name { get; set; } = null!;
        [Required]
        public string Description { get; set; } = null!;
        [Required]
        [StringLength(TerminalTypeConsts.CategoryMaxLength)]
        public string Category { get; set; } = null!;
        [Required]
        public string SupportedOperations { get; set; } = null!;
        [Required]
        public string SecurityFeatures { get; set; } = null!;
        [Required]
        public string ConnectivityRequirements { get; set; } = null!;
        [Required]
        public string PowerRequirements { get; set; } = null!;
        [Required]
        public string EnvironmentalRequirements { get; set; } = null!;
        [Required]
        public string ComplianceStandards { get; set; } = null!;
        [Required]
        public bool IsActive { get; set; }

        public string ConcurrencyStamp { get; set; } = null!;
    }
}