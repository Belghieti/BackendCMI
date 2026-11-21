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

namespace CMIBills.MerchantConfiguration.ActorRelationTypes
{
    public abstract class EfCoreActorRelationTypeRepositoryBase : EfCoreRepository<MerchantConfigurationDbContext, ActorRelationType, Guid>
    {
        public EfCoreActorRelationTypeRepositoryBase(IDbContextProvider<MerchantConfigurationDbContext> dbContextProvider)
            : base(dbContextProvider)
        {

        }

        public virtual async Task<List<ActorRelationType>> GetListAsync(
            string? filterText = null,
            string? code = null,
            string? label = null,
            string? description = null,
            bool? isActive = null,
            bool? isBidirectional = null,
            string? sorting = null,
            int maxResultCount = int.MaxValue,
            int skipCount = 0,
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter((await GetQueryableAsync()), filterText, code, label, description, isActive, isBidirectional);
            query = query.OrderBy(string.IsNullOrWhiteSpace(sorting) ? ActorRelationTypeConsts.GetDefaultSorting(false) : sorting);
            return await query.PageBy(skipCount, maxResultCount).ToListAsync(cancellationToken);
        }

        public virtual async Task<long> GetCountAsync(
            string? filterText = null,
            string? code = null,
            string? label = null,
            string? description = null,
            bool? isActive = null,
            bool? isBidirectional = null,
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter((await GetDbSetAsync()), filterText, code, label, description, isActive, isBidirectional);
            return await query.LongCountAsync(GetCancellationToken(cancellationToken));
        }

        protected virtual IQueryable<ActorRelationType> ApplyFilter(
            IQueryable<ActorRelationType> query,
            string? filterText = null,
            string? code = null,
            string? label = null,
            string? description = null,
            bool? isActive = null,
            bool? isBidirectional = null)
        {
            return query
                    .WhereIf(!string.IsNullOrWhiteSpace(filterText), e => e.Code!.Contains(filterText!) || e.Label!.Contains(filterText!) || e.Description!.Contains(filterText!))
                    .WhereIf(!string.IsNullOrWhiteSpace(code), e => e.Code.Contains(code))
                    .WhereIf(!string.IsNullOrWhiteSpace(label), e => e.Label.Contains(label))
                    .WhereIf(!string.IsNullOrWhiteSpace(description), e => e.Description.Contains(description))
                    .WhereIf(isActive.HasValue, e => e.IsActive == isActive)
                    .WhereIf(isBidirectional.HasValue, e => e.IsBidirectional == isBidirectional);
        }
    }
}