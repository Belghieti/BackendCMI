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

namespace CMIBills.MerchantConfiguration.OperatorBillers
{
    public abstract class OperatorBillerBase : AuditedEntity<Guid>, IMultiTenant, IHasConcurrencyStamp
    {
        public virtual Guid? TenantId { get; set; }

        public virtual Guid OperatorId { get; set; }

        public virtual Guid BillerId { get; set; }

        [NotNull]
        public virtual string RelationshipType { get; set; }

        public virtual DateTime StartDate { get; set; }

        public virtual DateTime EndDate { get; set; }

        public virtual bool IsActive { get; set; }

        public string ConcurrencyStamp { get; set; }

        protected OperatorBillerBase()
        {

        }

        public OperatorBillerBase(Guid id, Guid operatorId, Guid billerId, string relationshipType, DateTime startDate, DateTime endDate, bool isActive)
        {
            ConcurrencyStamp = Guid.NewGuid().ToString("N");
            Id = id;
            Check.NotNull(relationshipType, nameof(relationshipType));
            Check.Length(relationshipType, nameof(relationshipType), OperatorBillerConsts.RelationshipTypeMaxLength, 0);
            OperatorId = operatorId;
            BillerId = billerId;
            RelationshipType = relationshipType;
            StartDate = startDate;
            EndDate = endDate;
            IsActive = isActive;
        }

    }
}