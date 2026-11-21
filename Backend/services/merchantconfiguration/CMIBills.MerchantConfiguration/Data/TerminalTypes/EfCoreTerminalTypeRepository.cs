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

namespace CMIBills.MerchantConfiguration.TerminalTypes
{
    public abstract class EfCoreTerminalTypeRepositoryBase : EfCoreRepository<MerchantConfigurationDbContext, TerminalType, Guid>
    {
        public EfCoreTerminalTypeRepositoryBase(IDbContextProvider<MerchantConfigurationDbContext> dbContextProvider)
            : base(dbContextProvider)
        {

        }

        public virtual async Task<List<TerminalType>> GetListAsync(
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
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter((await GetQueryableAsync()), filterText, name, description, category, supportedOperations, securityFeatures, connectivityRequirements, powerRequirements, environmentalRequirements, complianceStandards, isActive);
            query = query.OrderBy(string.IsNullOrWhiteSpace(sorting) ? TerminalTypeConsts.GetDefaultSorting(false) : sorting);
            return await query.PageBy(skipCount, maxResultCount).ToListAsync(cancellationToken);
        }

        public virtual async Task<long> GetCountAsync(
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
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter((await GetDbSetAsync()), filterText, name, description, category, supportedOperations, securityFeatures, connectivityRequirements, powerRequirements, environmentalRequirements, complianceStandards, isActive);
            return await query.LongCountAsync(GetCancellationToken(cancellationToken));
        }

        protected virtual IQueryable<TerminalType> ApplyFilter(
            IQueryable<TerminalType> query,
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
            bool? isActive = null)
        {
            return query
                    .WhereIf(!string.IsNullOrWhiteSpace(filterText), e => e.Name!.Contains(filterText!) || e.Description!.Contains(filterText!) || e.Category!.Contains(filterText!) || e.SupportedOperations!.Contains(filterText!) || e.SecurityFeatures!.Contains(filterText!) || e.ConnectivityRequirements!.Contains(filterText!) || e.PowerRequirements!.Contains(filterText!) || e.EnvironmentalRequirements!.Contains(filterText!) || e.ComplianceStandards!.Contains(filterText!))
                    .WhereIf(!string.IsNullOrWhiteSpace(name), e => e.Name.Contains(name))
                    .WhereIf(!string.IsNullOrWhiteSpace(description), e => e.Description.Contains(description))
                    .WhereIf(!string.IsNullOrWhiteSpace(category), e => e.Category.Contains(category))
                    .WhereIf(!string.IsNullOrWhiteSpace(supportedOperations), e => e.SupportedOperations.Contains(supportedOperations))
                    .WhereIf(!string.IsNullOrWhiteSpace(securityFeatures), e => e.SecurityFeatures.Contains(securityFeatures))
                    .WhereIf(!string.IsNullOrWhiteSpace(connectivityRequirements), e => e.ConnectivityRequirements.Contains(connectivityRequirements))
                    .WhereIf(!string.IsNullOrWhiteSpace(powerRequirements), e => e.PowerRequirements.Contains(powerRequirements))
                    .WhereIf(!string.IsNullOrWhiteSpace(environmentalRequirements), e => e.EnvironmentalRequirements.Contains(environmentalRequirements))
                    .WhereIf(!string.IsNullOrWhiteSpace(complianceStandards), e => e.ComplianceStandards.Contains(complianceStandards))
                    .WhereIf(isActive.HasValue, e => e.IsActive == isActive);
        }
    }
}