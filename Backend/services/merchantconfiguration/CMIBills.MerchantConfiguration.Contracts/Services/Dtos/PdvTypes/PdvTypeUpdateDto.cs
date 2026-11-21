using System;
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;
using Volo.Abp.Domain.Entities;

namespace CMIBills.MerchantConfiguration.PdvTypes
{
    public abstract class PdvTypeUpdateDtoBase : IHasConcurrencyStamp
    {
        [Required]
        [StringLength(PdvTypeConsts.CodeMaxLength)]
        public string Code { get; set; } = null!;
        [Required]
        [StringLength(PdvTypeConsts.LabelMaxLength)]
        public string Label { get; set; } = null!;
        [Required]
        public string Description { get; set; } = null!;
        [Required]
        public bool IsActive { get; set; }

        public string ConcurrencyStamp { get; set; } = null!;
    }
}