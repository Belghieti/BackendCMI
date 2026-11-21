using System;
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;

namespace CMIBills.MerchantConfiguration.ActorRelations
{
    public abstract class ActorRelationCreateDtoBase
    {
        public Guid FromActorId { get; set; }
        public Guid ToActorId { get; set; }
        public Guid RelationTypeId { get; set; }
        public bool IsActive { get; set; }
        public DateTime ValidFrom { get; set; }
        public DateTime ValidUntil { get; set; }
    }
}