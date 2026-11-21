using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace CMIBills.MerchantConfiguration.TerminalOperatingSystems
{
    public partial interface ITerminalOperatingSystemRepository : IRepository<TerminalOperatingSystem, Guid>
    {
        Task<List<TerminalOperatingSystem>> GetListAsync(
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
            CancellationToken cancellationToken = default
        );

        Task<long> GetCountAsync(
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
            CancellationToken cancellationToken = default);
    }
}