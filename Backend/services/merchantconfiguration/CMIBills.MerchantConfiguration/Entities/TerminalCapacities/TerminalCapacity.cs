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

namespace CMIBills.MerchantConfiguration.TerminalCapacities
{
    public abstract class TerminalCapacityBase : AuditedEntity<Guid>, IMultiTenant, IHasConcurrencyStamp
    {
        public virtual Guid? TenantId { get; set; }

        [NotNull]
        public virtual string Name { get; set; }

        [NotNull]
        public virtual string Description { get; set; }

        [NotNull]
        public virtual string CapacityType { get; set; }

        public virtual long MaxValue { get; set; }

        [NotNull]
        public virtual string Unit { get; set; }

        [NotNull]
        public virtual string MeasurementMethod { get; set; }

        public virtual long BenchmarkValue { get; set; }

        public virtual bool IsActive { get; set; }

        public string ConcurrencyStamp { get; set; }

        protected TerminalCapacityBase()
        {

        }

        public TerminalCapacityBase(Guid id, string name, string description, string capacityType, long maxValue, string unit, string measurementMethod, long benchmarkValue, bool isActive)
        {
            ConcurrencyStamp = Guid.NewGuid().ToString("N");
            Id = id;
            Check.NotNull(name, nameof(name));
            Check.Length(name, nameof(name), TerminalCapacityConsts.NameMaxLength, 0);
            Check.NotNull(description, nameof(description));
            Check.NotNull(capacityType, nameof(capacityType));
            Check.Length(capacityType, nameof(capacityType), TerminalCapacityConsts.CapacityTypeMaxLength, 0);
            Check.NotNull(unit, nameof(unit));
            Check.Length(unit, nameof(unit), TerminalCapacityConsts.UnitMaxLength, 0);
            Check.NotNull(measurementMethod, nameof(measurementMethod));
            Check.Length(measurementMethod, nameof(measurementMethod), TerminalCapacityConsts.MeasurementMethodMaxLength, 0);
            Name = name;
            Description = description;
            CapacityType = capacityType;
            MaxValue = maxValue;
            Unit = unit;
            MeasurementMethod = measurementMethod;
            BenchmarkValue = benchmarkValue;
            IsActive = isActive;
        }

    }
}