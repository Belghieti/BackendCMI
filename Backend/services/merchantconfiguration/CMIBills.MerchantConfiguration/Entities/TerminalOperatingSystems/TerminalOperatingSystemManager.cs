using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using JetBrains.Annotations;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;
using Volo.Abp.Data;

namespace CMIBills.MerchantConfiguration.TerminalOperatingSystems
{
    public abstract class TerminalOperatingSystemManagerBase : DomainService
    {
        protected ITerminalOperatingSystemRepository _terminalOperatingSystemRepository;

        public TerminalOperatingSystemManagerBase(ITerminalOperatingSystemRepository terminalOperatingSystemRepository)
        {
            _terminalOperatingSystemRepository = terminalOperatingSystemRepository;
        }

        public virtual async Task<TerminalOperatingSystem> CreateAsync(
        string name, string version, string vendor, DateTime releaseDate, DateTime supportEndDate, string architecture, int minimumRam, int minimumStorage, string securityLevel, string updateFrequency, bool isActive, string licenseType)
        {
            Check.NotNullOrWhiteSpace(name, nameof(name));
            Check.Length(name, nameof(name), TerminalOperatingSystemConsts.NameMaxLength);
            Check.NotNullOrWhiteSpace(version, nameof(version));
            Check.Length(version, nameof(version), TerminalOperatingSystemConsts.VersionMaxLength);
            Check.NotNullOrWhiteSpace(vendor, nameof(vendor));
            Check.Length(vendor, nameof(vendor), TerminalOperatingSystemConsts.VendorMaxLength);
            Check.NotNull(releaseDate, nameof(releaseDate));
            Check.NotNull(supportEndDate, nameof(supportEndDate));
            Check.NotNullOrWhiteSpace(architecture, nameof(architecture));
            Check.Length(architecture, nameof(architecture), TerminalOperatingSystemConsts.ArchitectureMaxLength);
            Check.NotNullOrWhiteSpace(securityLevel, nameof(securityLevel));
            Check.Length(securityLevel, nameof(securityLevel), TerminalOperatingSystemConsts.SecurityLevelMaxLength);
            Check.NotNullOrWhiteSpace(updateFrequency, nameof(updateFrequency));
            Check.Length(updateFrequency, nameof(updateFrequency), TerminalOperatingSystemConsts.UpdateFrequencyMaxLength);
            Check.NotNullOrWhiteSpace(licenseType, nameof(licenseType));
            Check.Length(licenseType, nameof(licenseType), TerminalOperatingSystemConsts.LicenseTypeMaxLength);

            var terminalOperatingSystem = new TerminalOperatingSystem(
             GuidGenerator.Create(),
             name, version, vendor, releaseDate, supportEndDate, architecture, minimumRam, minimumStorage, securityLevel, updateFrequency, isActive, licenseType
             );

            return await _terminalOperatingSystemRepository.InsertAsync(terminalOperatingSystem);
        }

        public virtual async Task<TerminalOperatingSystem> UpdateAsync(
            Guid id,
            string name, string version, string vendor, DateTime releaseDate, DateTime supportEndDate, string architecture, int minimumRam, int minimumStorage, string securityLevel, string updateFrequency, bool isActive, string licenseType, [CanBeNull] string? concurrencyStamp = null
        )
        {
            Check.NotNullOrWhiteSpace(name, nameof(name));
            Check.Length(name, nameof(name), TerminalOperatingSystemConsts.NameMaxLength);
            Check.NotNullOrWhiteSpace(version, nameof(version));
            Check.Length(version, nameof(version), TerminalOperatingSystemConsts.VersionMaxLength);
            Check.NotNullOrWhiteSpace(vendor, nameof(vendor));
            Check.Length(vendor, nameof(vendor), TerminalOperatingSystemConsts.VendorMaxLength);
            Check.NotNull(releaseDate, nameof(releaseDate));
            Check.NotNull(supportEndDate, nameof(supportEndDate));
            Check.NotNullOrWhiteSpace(architecture, nameof(architecture));
            Check.Length(architecture, nameof(architecture), TerminalOperatingSystemConsts.ArchitectureMaxLength);
            Check.NotNullOrWhiteSpace(securityLevel, nameof(securityLevel));
            Check.Length(securityLevel, nameof(securityLevel), TerminalOperatingSystemConsts.SecurityLevelMaxLength);
            Check.NotNullOrWhiteSpace(updateFrequency, nameof(updateFrequency));
            Check.Length(updateFrequency, nameof(updateFrequency), TerminalOperatingSystemConsts.UpdateFrequencyMaxLength);
            Check.NotNullOrWhiteSpace(licenseType, nameof(licenseType));
            Check.Length(licenseType, nameof(licenseType), TerminalOperatingSystemConsts.LicenseTypeMaxLength);

            var terminalOperatingSystem = await _terminalOperatingSystemRepository.GetAsync(id);

            terminalOperatingSystem.Name = name;
            terminalOperatingSystem.Version = version;
            terminalOperatingSystem.Vendor = vendor;
            terminalOperatingSystem.ReleaseDate = releaseDate;
            terminalOperatingSystem.SupportEndDate = supportEndDate;
            terminalOperatingSystem.Architecture = architecture;
            terminalOperatingSystem.MinimumRam = minimumRam;
            terminalOperatingSystem.MinimumStorage = minimumStorage;
            terminalOperatingSystem.SecurityLevel = securityLevel;
            terminalOperatingSystem.UpdateFrequency = updateFrequency;
            terminalOperatingSystem.IsActive = isActive;
            terminalOperatingSystem.LicenseType = licenseType;

            terminalOperatingSystem.SetConcurrencyStampIfNotNull(concurrencyStamp);
            return await _terminalOperatingSystemRepository.UpdateAsync(terminalOperatingSystem);
        }

    }
}