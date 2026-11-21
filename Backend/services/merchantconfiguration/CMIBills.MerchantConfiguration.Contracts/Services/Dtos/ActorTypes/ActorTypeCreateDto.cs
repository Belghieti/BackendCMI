using System;
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;

namespace CMIBills.MerchantConfiguration.ActorTypes
{
    public abstract class ActorTypeCreateDtoBase
    {
        [Required]
        [StringLength(ActorTypeConsts.CodeMaxLength)]
        public string Code { get; set; } = null!;
        [Required]
        [StringLength(ActorTypeConsts.LabelMaxLength)]
        public string Label { get; set; } = null!;
        [Required]
        public string Description { get; set; } = null!;
        [Required]
        public bool IsActive { get; set; }
    }
}