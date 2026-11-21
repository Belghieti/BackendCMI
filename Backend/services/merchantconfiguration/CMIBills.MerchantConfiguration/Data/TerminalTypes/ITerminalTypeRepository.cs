using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace CMIBills.MerchantConfiguration.TerminalTypes
{
    public partial interface ITerminalTypeRepository : IRepository<TerminalType, Guid>
    {
        Task<List<TerminalType>> GetListAsync(
            string? filterText = null,
            string? name = null,
            string? description = null,
            string? category = null,
            string? supportedOperations = null,
            string? securityFeatures = null,
            string? connectivityRequirements = null,
            string? powerRequirements = null,
            string? environmentalRequirements = null,
            string? complianceStandards = null,
            bool? isActive = null,
            string? sorting = null,
            int maxResultCount = int.MaxValue,
            int skipCount = 0,
            CancellationToken cancellationToken = default
        );

        Task<long> GetCountAsync(
            string? filterText = null,
            string? name = null,
            string? description = null,
            string? category = null,
            string? supportedOperations = null,
            string? securityFeatures = null,
            string? connectivityRequirements = null,
            string? powerRequirements = null,
            string? environmentalRequirements = null,
            string? complianceStandards = null,
            bool? isActive = null,
            CancellationToken cancellationToken = default);
    }
}