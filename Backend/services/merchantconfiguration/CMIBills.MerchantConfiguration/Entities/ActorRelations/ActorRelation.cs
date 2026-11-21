using System;
using System.Linq;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;
using JetBrains.Annotations;

using Volo.Abp;

namespace CMIBills.MerchantConfiguration.ActorRelations
{
    public abstract class ActorRelationBase : FullAuditedAggregateRoot<Guid>, IMultiTenant
    {
        public virtual Guid? TenantId { get; set; }

        public virtual Guid FromActorId { get; set; }

        public virtual Guid ToActorId { get; set; }

        public virtual Guid RelationTypeId { get; set; }

        public virtual bool IsActive { get; set; }

        public virtual DateTime ValidFrom { get; set; }

        public virtual DateTime ValidUntil { get; set; }

        protected ActorRelationBase()
        {

        }

        public ActorRelationBase(Guid id, Guid fromActorId, Guid toActorId, Guid relationTypeId, bool isActive, DateTime validFrom, DateTime validUntil)
        {

            Id = id;
            FromActorId = fromActorId;
            ToActorId = toActorId;
            RelationTypeId = relationTypeId;
            IsActive = isActive;
            ValidFrom = validFrom;
            ValidUntil = validUntil;
        }

    }
}