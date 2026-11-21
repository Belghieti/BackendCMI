using System;
using System.Linq;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;
using JetBrains.Annotations;

using Volo.Abp;

namespace CMIBills.MerchantConfiguration.Bills
{
    public abstract class BillBase : FullAuditedAggregateRoot<Guid>, IMultiTenant
    {
        public virtual Guid? TenantId { get; set; }

        public virtual Guid BillerId { get; set; }

        [NotNull]
        public virtual string Reference { get; set; }

        [NotNull]
        public virtual string ExternalReference { get; set; }

        [NotNull]
        public virtual string Name { get; set; }

        [CanBeNull]
        public virtual string? Description { get; set; }

        [CanBeNull]
        public virtual string? Category { get; set; }

        [CanBeNull]
        public virtual string? Currency { get; set; }

        [CanBeNull]
        public virtual string? Priority { get; set; }

        [CanBeNull]
        public virtual string? Status { get; set; }

        [CanBeNull]
        public virtual string? FtouratiId { get; set; }

        public virtual DateTime SyncDate { get; set; }

        public virtual bool IsActive { get; set; }

        [CanBeNull]
        public virtual string? Notes { get; set; }

        protected BillBase()
        {

        }

        public BillBase(Guid id, Guid billerId, string reference, string externalReference, string name, DateTime syncDate, bool isActive, string? description = null, string? category = null, string? currency = null, string? priority = null, string? status = null, string? ftouratiId = null, string? notes = null)
        {

            Id = id;
            Check.NotNull(reference, nameof(reference));
            Check.NotNull(externalReference, nameof(externalReference));
            Check.NotNull(name, nameof(name));
            BillerId = billerId;
            Reference = reference;
            ExternalReference = externalReference;
            Name = name;
            SyncDate = syncDate;
            IsActive = isActive;
            Description = description;
            Category = category;
            Currency = currency;
            Priority = priority;
            Status = status;
            FtouratiId = ftouratiId;
            Notes = notes;
        }

    }
}