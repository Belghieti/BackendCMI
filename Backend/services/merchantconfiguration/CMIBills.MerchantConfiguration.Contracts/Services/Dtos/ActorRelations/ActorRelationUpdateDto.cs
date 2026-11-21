using System;
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;
using Volo.Abp.Domain.Entities;

namespace CMIBills.MerchantConfiguration.ActorRelations
{
    public abstract class ActorRelationUpdateDtoBase : IHasConcurrencyStamp
    {
        public Guid FromActorId { get; set; }
        public Guid ToActorId { get; set; }
        public Guid RelationTypeId { get; set; }
        public bool IsActive { get; set; }
        public DateTime ValidFrom { get; set; }
        public DateTime ValidUntil { get; set; }

        public string ConcurrencyStamp { get; set; } = null!;
    }
}