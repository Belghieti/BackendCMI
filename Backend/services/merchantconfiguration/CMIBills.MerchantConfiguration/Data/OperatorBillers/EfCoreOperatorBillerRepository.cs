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

namespace CMIBills.MerchantConfiguration.OperatorBillers
{
    public abstract class EfCoreOperatorBillerRepositoryBase : EfCoreRepository<MerchantConfigurationDbContext, OperatorBiller, Guid>
    {
        public EfCoreOperatorBillerRepositoryBase(IDbContextProvider<MerchantConfigurationDbContext> dbContextProvider)
            : base(dbContextProvider)
        {

        }

        public virtual async Task<List<OperatorBiller>> GetListAsync(
            string? filterText = null,
            Guid? operatorId = null,
            Guid? billerId = null,
            string? relationshipType = null,
            DateTime? startDateMin = null,
            DateTime? startDateMax = null,
            DateTime? endDateMin = null,
            DateTime? endDateMax = null,
            bool? isActive = null,
            string? sorting = null,
            int maxResultCount = int.MaxValue,
            int skipCount = 0,
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter((await GetQueryableAsync()), filterText, operatorId, billerId, relationshipType, startDateMin, startDateMax, endDateMin, endDateMax, isActive);
            query = query.OrderBy(string.IsNullOrWhiteSpace(sorting) ? OperatorBillerConsts.GetDefaultSorting(false) : sorting);
            return await query.PageBy(skipCount, maxResultCount).ToListAsync(cancellationToken);
        }

        public virtual async Task<long> GetCountAsync(
            string? filterText = null,
            Guid? operatorId = null,
            Guid? billerId = null,
            string? relationshipType = null,
            DateTime? startDateMin = null,
            DateTime? startDateMax = null,
            DateTime? endDateMin = null,
            DateTime? endDateMax = null,
            bool? isActive = null,
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter((await GetDbSetAsync()), filterText, operatorId, billerId, relationshipType, startDateMin, startDateMax, endDateMin, endDateMax, isActive);
            return await query.LongCountAsync(GetCancellationToken(cancellationToken));
        }

        protected virtual IQueryable<OperatorBiller> ApplyFilter(
            IQueryable<OperatorBiller> query,
            string? filterText = null,
            Guid? operatorId = null,
            Guid? billerId = null,
            string? relationshipType = null,
            DateTime? startDateMin = null,
            DateTime? startDateMax = null,
            DateTime? endDateMin = null,
            DateTime? endDateMax = null,
            bool? isActive = null)
        {
            return query
                    .WhereIf(!string.IsNullOrWhiteSpace(filterText), e => e.RelationshipType!.Contains(filterText!))
                    .WhereIf(operatorId.HasValue, e => e.OperatorId == operatorId)
                    .WhereIf(billerId.HasValue, e => e.BillerId == billerId)
                    .WhereIf(!string.IsNullOrWhiteSpace(relationshipType), e => e.RelationshipType.Contains(relationshipType))
                    .WhereIf(startDateMin.HasValue, e => e.StartDate >= startDateMin!.Value)
                    .WhereIf(startDateMax.HasValue, e => e.StartDate <= startDateMax!.Value)
                    .WhereIf(endDateMin.HasValue, e => e.EndDate >= endDateMin!.Value)
                    .WhereIf(endDateMax.HasValue, e => e.EndDate <= endDateMax!.Value)
                    .WhereIf(isActive.HasValue, e => e.IsActive == isActive);
        }
    }
}