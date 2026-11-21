using System;
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;

namespace CMIBills.MerchantConfiguration.TerminalStatuses
{
    public abstract class TerminalStatusCreateDtoBase
    {
        [Required]
        [StringLength(TerminalStatusConsts.CodeMaxLength)]
        public string Code { get; set; } = null!;
        [Required]
        [StringLength(TerminalStatusConsts.LabelMaxLength)]
        public string Label { get; set; } = null!;
        [Required]
        public string Description { get; set; } = null!;
        [Required]
        public bool IsActive { get; set; }
    }
}