using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Dynamic.Core;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;
using CMIBills.MerchantConfiguration.Data;

namespace CMIBills.MerchantConfiguration.TerminalOperatingSystems
{
    public abstract class EfCoreTerminalOperatingSystemRepositoryBase : EfCoreRepository<MerchantConfigurationDbContext, TerminalOperatingSystem, Guid>
    {
        public EfCoreTerminalOperatingSystemRepositoryBase(IDbContextProvider<MerchantConfigurationDbContext> dbContextProvider)
            : base(dbContextProvider)
        {

        }

        public virtual async Task<List<TerminalOperatingSystem>> GetListAsync(
            string? filterText = null,
            string? name = null,
            string? version = null,
            string? vendor = null,
            DateTime? releaseDateMin = null,
            DateTime? releaseDateMax = null,
            DateTime? supportEndDateMin = null,
            DateTime? supportEndDateMax = null,
            string? architecture = null,
            int? minimumRamMin = null,
            int? minimumRamMax = null,
            int? minimumStorageMin = null,
            int? minimumStorageMax = null,
            string? securityLevel = null,
            string? updateFrequency = null,
            bool? isActive = null,
            string? licenseType = null,
            string? sorting = null,
            int maxResultCount = int.MaxValue,
            int skipCount = 0,
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter((await GetQueryableAsync()), filterText, name, version, vendor, releaseDateMin, releaseDateMax, supportEndDateMin, supportEndDateMax, architecture, minimumRamMin, minimumRamMax, minimumStorageMin, minimumStorageMax, securityLevel, updateFrequency, isActive, licenseType);
            query = query.OrderBy(string.IsNullOrWhiteSpace(sorting) ? TerminalOperatingSystemConsts.GetDefaultSorting(false) : sorting);
            return await query.PageBy(skipCount, maxResultCount).ToListAsync(cancellationToken);
        }

        public virtual async Task<long> GetCountAsync(
            string? filterText = null,
            string? name = null,
            string? version = null,
            string? vendor = null,
            DateTime? releaseDateMin = null,
            DateTime? releaseDateMax = null,
            DateTime? supportEndDateMin = null,
            DateTime? supportEndDateMax = null,
            string? architecture = null,
            int? minimumRamMin = null,
            int? minimumRamMax = null,
            int? minimumStorageMin = null,
            int? minimumStorageMax = null,
            string? securityLevel = null,
            string? updateFrequency = null,
            bool? isActive = null,
            string? licenseType = null,
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter((await GetDbSetAsync()), filterText, name, version, vendor, releaseDateMin, releaseDateMax, supportEndDateMin, supportEndDateMax, architecture, minimumRamMin, minimumRamMax, minimumStorageMin, minimumStorageMax, securityLevel, updateFrequency, isActive, licenseType);
            return await query.LongCountAsync(GetCancellationToken(cancellationToken));
        }

        protected virtual IQueryable<TerminalOperatingSystem> ApplyFilter(
            IQueryable<TerminalOperatingSystem> query,
            string? filterText = null,
            string? name = null,
            string? version = null,
            string? vendor = null,
            DateTime? releaseDateMin = null,
            DateTime? releaseDateMax = null,
            DateTime? supportEndDateMin = null,
            DateTime? supportEndDateMax = null,
            string? architecture = null,
            int? minimumRamMin = null,
            int? minimumRamMax = null,
            int? minimumStorageMin = null,
            int? minimumStorageMax = null,
            string? securityLevel = null,
            string? updateFrequency = null,
            bool? isActive = null,
            string? licenseType = null)
        {
            return query
                    .WhereIf(!string.IsNullOrWhiteSpace(filterText), e => e.Name!.Contains(filterText!) || e.Version!.Contains(filterText!) || e.Vendor!.Contains(filterText!) || e.Architecture!.Contains(filterText!) || e.SecurityLevel!.Contains(filterText!) || e.UpdateFrequency!.Contains(filterText!) || e.LicenseType!.Contains(filterText!))
                    .WhereIf(!string.IsNullOrWhiteSpace(name), e => e.Name.Contains(name))
                    .WhereIf(!string.IsNullOrWhiteSpace(version), e => e.Version.Contains(version))
                    .WhereIf(!string.IsNullOrWhiteSpace(vendor), e => e.Vendor.Contains(vendor))
                    .WhereIf(releaseDateMin.HasValue, e => e.ReleaseDate >= releaseDateMin!.Value)
                    .WhereIf(releaseDateMax.HasValue, e => e.ReleaseDate <= releaseDateMax!.Value)
                    .WhereIf(supportEndDateMin.HasValue, e => e.SupportEndDate >= supportEndDateMin!.Value)
                    .WhereIf(supportEndDateMax.HasValue, e => e.SupportEndDate <= supportEndDateMax!.Value)
                    .WhereIf(!string.IsNullOrWhiteSpace(architecture), e => e.Architecture.Contains(architecture))
                    .WhereIf(minimumRamMin.HasValue, e => e.MinimumRam >= minimumRamMin!.Value)
                    .WhereIf(minimumRamMax.HasValue, e => e.MinimumRam <= minimumRamMax!.Value)
                    .WhereIf(minimumStorageMin.HasValue, e => e.MinimumStorage >= minimumStorageMin!.Value)
                    .WhereIf(minimumStorageMax.HasValue, e => e.MinimumStorage <= minimumStorageMax!.Value)
                    .WhereIf(!string.IsNullOrWhiteSpace(securityLevel), e => e.SecurityLevel.Contains(securityLevel))
                    .WhereIf(!string.IsNullOrWhiteSpace(updateFrequency), e => e.UpdateFrequency.Contains(updateFrequency))
                    .WhereIf(isActive.HasValue, e => e.IsActive == isActive)
                    .WhereIf(!string.IsNullOrWhiteSpace(licenseType), e => e.LicenseType.Contains(licenseType));
        }
    }
}