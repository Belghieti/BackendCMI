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

namespace CMIBills.MerchantConfiguration.TerminalOperatingSystems
{
    public abstract class TerminalOperatingSystemBase : AuditedEntity<Guid>, IMultiTenant, IHasConcurrencyStamp
    {
        public virtual Guid? TenantId { get; set; }

        [NotNull]
        public virtual string Name { get; set; }

        [NotNull]
        public virtual string Version { get; set; }

        [NotNull]
        public virtual string Vendor { get; set; }

        public virtual DateTime ReleaseDate { get; set; }

        public virtual DateTime SupportEndDate { get; set; }

        [NotNull]
        public virtual string Architecture { get; set; }

        public virtual int MinimumRam { get; set; }

        public virtual int MinimumStorage { get; set; }

        [NotNull]
        public virtual string SecurityLevel { get; set; }

        [NotNull]
        public virtual string UpdateFrequency { get; set; }

        public virtual bool IsActive { get; set; }

        [NotNull]
        public virtual string LicenseType { get; set; }

        public string ConcurrencyStamp { get; set; }

        protected TerminalOperatingSystemBase()
        {

        }

        public TerminalOperatingSystemBase(Guid id, string name, string version, string vendor, DateTime releaseDate, DateTime supportEndDate, string architecture, int minimumRam, int minimumStorage, string securityLevel, string updateFrequency, bool isActive, string licenseType)
        {
            ConcurrencyStamp = Guid.NewGuid().ToString("N");
            Id = id;
            Check.NotNull(name, nameof(name));
            Check.Length(name, nameof(name), TerminalOperatingSystemConsts.NameMaxLength, 0);
            Check.NotNull(version, nameof(version));
            Check.Length(version, nameof(version), TerminalOperatingSystemConsts.VersionMaxLength, 0);
            Check.NotNull(vendor, nameof(vendor));
            Check.Length(vendor, nameof(vendor), TerminalOperatingSystemConsts.VendorMaxLength, 0);
            Check.NotNull(architecture, nameof(architecture));
            Check.Length(architecture, nameof(architecture), TerminalOperatingSystemConsts.ArchitectureMaxLength, 0);
            Check.NotNull(securityLevel, nameof(securityLevel));
            Check.Length(securityLevel, nameof(securityLevel), TerminalOperatingSystemConsts.SecurityLevelMaxLength, 0);
            Check.NotNull(updateFrequency, nameof(updateFrequency));
            Check.Length(updateFrequency, nameof(updateFrequency), TerminalOperatingSystemConsts.UpdateFrequencyMaxLength, 0);
            Check.NotNull(licenseType, nameof(licenseType));
            Check.Length(licenseType, nameof(licenseType), TerminalOperatingSystemConsts.LicenseTypeMaxLength, 0);
            Name = name;
            Version = version;
            Vendor = vendor;
            ReleaseDate = releaseDate;
            SupportEndDate = supportEndDate;
            Architecture = architecture;
            MinimumRam = minimumRam;
            MinimumStorage = minimumStorage;
            SecurityLevel = securityLevel;
            UpdateFrequency = updateFrequency;
            IsActive = isActive;
            LicenseType = licenseType;
        }

    }
}