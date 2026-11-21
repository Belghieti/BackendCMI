using System;
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;
using Volo.Abp.Domain.Entities;

namespace CMIBills.MerchantConfiguration.Actors
{
    public abstract class ActorUpdateDtoBase : IHasConcurrencyStamp
    {
        [Required]
        [StringLength(ActorConsts.NameMaxLength)]
        public string Name { get; set; } = null!;
        [Required]
        [StringLength(ActorConsts.CodeMaxLength)]
        public string Code { get; set; } = null!;
        [Required]
        public string Description { get; set; } = null!;
        [Required]
        public bool IsActive { get; set; }
        public Guid ActorTypeId { get; set; }

        public string ConcurrencyStamp { get; set; } = null!;
    }
}