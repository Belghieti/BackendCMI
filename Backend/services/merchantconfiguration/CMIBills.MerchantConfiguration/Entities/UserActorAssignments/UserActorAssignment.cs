using CMIBills.MerchantConfiguration.Enums;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;
using JetBrains.Annotations;

using Volo.Abp;

namespace CMIBills.MerchantConfiguration.UserActorAssignments
{
    public abstract class UserActorAssignmentBase : FullAuditedAggregateRoot<Guid>, IMultiTenant
    {
        public virtual Guid? TenantId { get; set; }

        public virtual Guid UserId { get; set; }

        public virtual Guid ActorId { get; set; }

        public virtual ActorType AssignedActorType { get; set; }

        public virtual bool IsActive { get; set; }

        public virtual Guid? AssignedBy { get; set; }

        public virtual DateTime? ExpiresAt { get; set; }

        [CanBeNull]
        public virtual string? Reason { get; set; }

        protected UserActorAssignmentBase()
        {

        }

        public UserActorAssignmentBase(Guid id, Guid userId, Guid actorId, ActorType assignedActorType, bool isActive, Guid? assignedBy = null, DateTime? expiresAt = null, string? reason = null)
        {

            Id = id;
            UserId = userId;
            ActorId = actorId;
            AssignedActorType = assignedActorType;
            IsActive = isActive;
            AssignedBy = assignedBy;
            ExpiresAt = expiresAt;
            Reason = reason;
        }

    }
}