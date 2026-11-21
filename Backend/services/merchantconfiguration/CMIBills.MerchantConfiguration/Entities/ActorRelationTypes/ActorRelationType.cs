using System;
using System.Linq;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;
using JetBrains.Annotations;
using Volo.Abp.Domain.Entities;

using Volo.Abp;

namespace CMIBills.MerchantConfiguration.ActorRelationTypes
{
    public abstract class ActorRelationTypeBase : AuditedEntity<Guid>, IMultiTenant, IHasConcurrencyStamp
    {
        public virtual Guid? TenantId { get; set; }

        [CanBeNull]
        public virtual string? Code { get; set; }

        [NotNull]
        public virtual string Label { get; set; }

        [CanBeNull]
        public virtual string? Description { get; set; }

        public virtual bool IsActive { get; set; }

        public virtual bool IsBidirectional { get; set; }

        public string ConcurrencyStamp { get; set; }

        protected ActorRelationTypeBase()
        {

        }

        public ActorRelationTypeBase(Guid id, string label, bool isActive, bool isBidirectional, string? code = null, string? description = null)
        {
            ConcurrencyStamp = Guid.NewGuid().ToString("N");
            Id = id;
            Check.NotNull(label, nameof(label));
            Label = label;
            IsActive = isActive;
            IsBidirectional = isBidirectional;
            Code = code;
            Description = description;
        }

    }
}