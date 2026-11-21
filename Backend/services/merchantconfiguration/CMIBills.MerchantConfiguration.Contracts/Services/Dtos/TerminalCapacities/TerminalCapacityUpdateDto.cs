using System;
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;
using Volo.Abp.Domain.Entities;

namespace CMIBills.MerchantConfiguration.TerminalCapacities
{
    public abstract class TerminalCapacityUpdateDtoBase : IHasConcurrencyStamp
    {
        [Required]
        [StringLength(TerminalCapacityConsts.NameMaxLength)]
        public string Name { get; set; } = null!;
        [Required]
        public string Description { get; set; } = null!;
        [Required]
        [StringLength(TerminalCapacityConsts.CapacityTypeMaxLength)]
        public string CapacityType { get; set; } = null!;
        [Required]
        public long MaxValue { get; set; }
        [Required]
        [StringLength(TerminalCapacityConsts.UnitMaxLength)]
        public string Unit { get; set; } = null!;
        [Required]
        [StringLength(TerminalCapacityConsts.MeasurementMethodMaxLength)]
        public string MeasurementMethod { get; set; } = null!;
        [Required]
        public long BenchmarkValue { get; set; }
        [Required]
        public bool IsActive { get; set; }

        public string ConcurrencyStamp { get; set; } = null!;
    }
}