using System;
using System.Linq;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;
using JetBrains.Annotations;

using Volo.Abp;

namespace CMIBills.MerchantConfiguration.Actors
{
    public abstract class ActorBase : FullAuditedAggregateRoot<Guid>, IMultiTenant
    {
        public virtual Guid? TenantId { get; set; }

        [NotNull]
        public virtual string Name { get; set; }

        [NotNull]
        public virtual string Code { get; set; }

        [NotNull]
        public virtual string Description { get; set; }

        public virtual bool IsActive { get; set; }

        public virtual Guid ActorTypeId { get; set; }

        protected ActorBase()
        {

        }

        public ActorBase(Guid id, string name, string code, string description, bool isActive, Guid actorTypeId)
        {

            Id = id;
            Check.NotNull(name, nameof(name));
            Check.Length(name, nameof(name), ActorConsts.NameMaxLength, 0);
            Check.NotNull(code, nameof(code));
            Check.Length(code, nameof(code), ActorConsts.CodeMaxLength, 0);
            Check.NotNull(description, nameof(description));
            Name = name;
            Code = code;
            Description = description;
            IsActive = isActive;
            ActorTypeId = actorTypeId;
        }

    }
}