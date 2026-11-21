using System;
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;

namespace CMIBills.MerchantConfiguration.PdvTypes
{
    public abstract class PdvTypeCreateDtoBase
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
    }
}