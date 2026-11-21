using System;
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;

namespace CMIBills.MerchantConfiguration.ActorRelationTypes
{
    public abstract class ActorRelationTypeCreateDtoBase
    {
        public string? Code { get; set; }
        [Required]
        public string Label { get; set; } = null!;
        public string? Description { get; set; }
        public bool IsActive { get; set; } = true;
        public bool IsBidirectional { get; set; } = false;
    }
}