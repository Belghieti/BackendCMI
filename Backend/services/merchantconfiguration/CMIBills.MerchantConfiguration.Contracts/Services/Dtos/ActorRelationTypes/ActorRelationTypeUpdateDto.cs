using System;
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;
using Volo.Abp.Domain.Entities;

namespace CMIBills.MerchantConfiguration.ActorRelationTypes
{
    public abstract class ActorRelationTypeUpdateDtoBase : IHasConcurrencyStamp
    {
        public string? Code { get; set; }
        [Required]
        public string Label { get; set; } = null!;
        public string? Description { get; set; }
        public bool IsActive { get; set; }
        public bool IsBidirectional { get; set; }

        public string ConcurrencyStamp { get; set; } = null!;
    }
}