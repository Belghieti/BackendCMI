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

namespace CMIBills.MerchantConfiguration.TerminalTypes
{
    public abstract class TerminalTypeBase : AuditedEntity<Guid>, IMultiTenant, IHasConcurrencyStamp
    {
        public virtual Guid? TenantId { get; set; }

        [NotNull]
        public virtual string Name { get; set; }

        [NotNull]
        public virtual string Description { get; set; }

        [NotNull]
        public virtual string Category { get; set; }

        [NotNull]
        public virtual string SupportedOperations { get; set; }

        [NotNull]
        public virtual string SecurityFeatures { get; set; }

        [NotNull]
        public virtual string ConnectivityRequirements { get; set; }

        [NotNull]
        public virtual string PowerRequirements { get; set; }

        [NotNull]
        public virtual string EnvironmentalRequirements { get; set; }

        [NotNull]
        public virtual string ComplianceStandards { get; set; }

        public virtual bool IsActive { get; set; }

        public string ConcurrencyStamp { get; set; }

        protected TerminalTypeBase()
        {

        }

        public TerminalTypeBase(Guid id, string name, string description, string category, string supportedOperations, string securityFeatures, string connectivityRequirements, string powerRequirements, string environmentalRequirements, string complianceStandards, bool isActive)
        {
            ConcurrencyStamp = Guid.NewGuid().ToString("N");
            Id = id;
            Check.NotNull(name, nameof(name));
            Check.Length(name, nameof(name), TerminalTypeConsts.NameMaxLength, 0);
            Check.NotNull(description, nameof(description));
            Check.NotNull(category, nameof(category));
            Check.Length(category, nameof(category), TerminalTypeConsts.CategoryMaxLength, 0);
            Check.NotNull(supportedOperations, nameof(supportedOperations));
            Check.NotNull(securityFeatures, nameof(securityFeatures));
            Check.NotNull(connectivityRequirements, nameof(connectivityRequirements));
            Check.NotNull(powerRequirements, nameof(powerRequirements));
            Check.NotNull(environmentalRequirements, nameof(environmentalRequirements));
            Check.NotNull(complianceStandards, nameof(complianceStandards));
            Name = name;
            Description = description;
            Category = category;
            SupportedOperations = supportedOperations;
            SecurityFeatures = securityFeatures;
            ConnectivityRequirements = connectivityRequirements;
            PowerRequirements = powerRequirements;
            EnvironmentalRequirements = environmentalRequirements;
            ComplianceStandards = complianceStandards;
            IsActive = isActive;
        }

    }
}