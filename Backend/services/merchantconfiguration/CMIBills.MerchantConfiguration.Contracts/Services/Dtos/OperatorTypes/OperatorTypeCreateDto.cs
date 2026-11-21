using System;
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;

namespace CMIBills.MerchantConfiguration.OperatorTypes
{
    public abstract class OperatorTypeCreateDtoBase
    {
        [Required]
        [StringLength(OperatorTypeConsts.CodeMaxLength)]
        public string Code { get; set; } = null!;
        [Required]
        [StringLength(OperatorTypeConsts.LabelMaxLength)]
        public string Label { get; set; } = null!;
        [Required]
        public string Description { get; set; } = null!;
        [Required]
        public bool IsActive { get; set; }
    }
}