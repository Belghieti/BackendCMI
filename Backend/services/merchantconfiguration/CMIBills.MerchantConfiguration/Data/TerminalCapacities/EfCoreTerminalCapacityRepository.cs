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

namespace CMIBills.MerchantConfiguration.TerminalCapacities
{
    public abstract class EfCoreTerminalCapacityRepositoryBase : EfCoreRepository<MerchantConfigurationDbContext, TerminalCapacity, Guid>
    {
        public EfCoreTerminalCapacityRepositoryBase(IDbContextProvider<MerchantConfigurationDbContext> dbContextProvider)
            : base(dbContextProvider)
        {

        }

        public virtual async Task<List<TerminalCapacity>> GetListAsync(
            string? filterText = null,
            string? name = null,
            string? description = null,
            string? capacityType = null,
            long? maxValueMin = null,
            long? maxValueMax = null,
            string? unit = null,
            string? measurementMethod = null,
            long? benchmarkValueMin = null,
            long? benchmarkValueMax = null,
            bool? isActive = null,
            string? sorting = null,
            int maxResultCount = int.MaxValue,
            int skipCount = 0,
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter((await GetQueryableAsync()), filterText, name, description, capacityType, maxValueMin, maxValueMax, unit, measurementMethod, benchmarkValueMin, benchmarkValueMax, isActive);
            query = query.OrderBy(string.IsNullOrWhiteSpace(sorting) ? TerminalCapacityConsts.GetDefaultSorting(false) : sorting);
            return await query.PageBy(skipCount, maxResultCount).ToListAsync(cancellationToken);
        }

        public virtual async Task<long> GetCountAsync(
            string? filterText = null,
            string? name = null,
            string? description = null,
            string? capacityType = null,
            long? maxValueMin = null,
            long? maxValueMax = null,
            string? unit = null,
            string? measurementMethod = null,
            long? benchmarkValueMin = null,
            long? benchmarkValueMax = null,
            bool? isActive = null,
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter((await GetDbSetAsync()), filterText, name, description, capacityType, maxValueMin, maxValueMax, unit, measurementMethod, benchmarkValueMin, benchmarkValueMax, isActive);
            return await query.LongCountAsync(GetCancellationToken(cancellationToken));
        }

        protected virtual IQueryable<TerminalCapacity> ApplyFilter(
            IQueryable<TerminalCapacity> query,
            string? filterText = null,
            string? name = null,
            string? description = null,
            string? capacityType = null,
            long? maxValueMin = null,
            long? maxValueMax = null,
            string? unit = null,
            string? measurementMethod = null,
            long? benchmarkValueMin = null,
            long? benchmarkValueMax = null,
            bool? isActive = null)
        {
            return query
                    .WhereIf(!string.IsNullOrWhiteSpace(filterText), e => e.Name!.Contains(filterText!) || e.Description!.Contains(filterText!) || e.CapacityType!.Contains(filterText!) || e.Unit!.Contains(filterText!) || e.MeasurementMethod!.Contains(filterText!))
                    .WhereIf(!string.IsNullOrWhiteSpace(name), e => e.Name.Contains(name))
                    .WhereIf(!string.IsNullOrWhiteSpace(description), e => e.Description.Contains(description))
                    .WhereIf(!string.IsNullOrWhiteSpace(capacityType), e => e.CapacityType.Contains(capacityType))
                    .WhereIf(maxValueMin.HasValue, e => e.MaxValue >= maxValueMin!.Value)
                    .WhereIf(maxValueMax.HasValue, e => e.MaxValue <= maxValueMax!.Value)
                    .WhereIf(!string.IsNullOrWhiteSpace(unit), e => e.Unit.Contains(unit))
                    .WhereIf(!string.IsNullOrWhiteSpace(measurementMethod), e => e.MeasurementMethod.Contains(measurementMethod))
                    .WhereIf(benchmarkValueMin.HasValue, e => e.BenchmarkValue >= benchmarkValueMin!.Value)
                    .WhereIf(benchmarkValueMax.HasValue, e => e.BenchmarkValue <= benchmarkValueMax!.Value)
                    .WhereIf(isActive.HasValue, e => e.IsActive == isActive);
        }
    }
}