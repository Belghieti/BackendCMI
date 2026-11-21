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

namespace CMIBills.MerchantConfiguration.ActorRelations
{
    public abstract class EfCoreActorRelationRepositoryBase : EfCoreRepository<MerchantConfigurationDbContext, ActorRelation, Guid>
    {
        public EfCoreActorRelationRepositoryBase(IDbContextProvider<MerchantConfigurationDbContext> dbContextProvider)
            : base(dbContextProvider)
        {

        }

        public virtual async Task<List<ActorRelation>> GetListAsync(
            string? filterText = null,
            Guid? fromActorId = null,
            Guid? toActorId = null,
            Guid? relationTypeId = null,
            bool? isActive = null,
            DateTime? validFromMin = null,
            DateTime? validFromMax = null,
            DateTime? validUntilMin = null,
            DateTime? validUntilMax = null,
            string? sorting = null,
            int maxResultCount = int.MaxValue,
            int skipCount = 0,
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter((await GetQueryableAsync()), filterText, fromActorId, toActorId, relationTypeId, isActive, validFromMin, validFromMax, validUntilMin, validUntilMax);
            query = query.OrderBy(string.IsNullOrWhiteSpace(sorting) ? ActorRelationConsts.GetDefaultSorting(false) : sorting);
            return await query.PageBy(skipCount, maxResultCount).ToListAsync(cancellationToken);
        }

        public virtual async Task<long> GetCountAsync(
            string? filterText = null,
            Guid? fromActorId = null,
            Guid? toActorId = null,
            Guid? relationTypeId = null,
            bool? isActive = null,
            DateTime? validFromMin = null,
            DateTime? validFromMax = null,
            DateTime? validUntilMin = null,
            DateTime? validUntilMax = null,
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter((await GetDbSetAsync()), filterText, fromActorId, toActorId, relationTypeId, isActive, validFromMin, validFromMax, validUntilMin, validUntilMax);
            return await query.LongCountAsync(GetCancellationToken(cancellationToken));
        }

        protected virtual IQueryable<ActorRelation> ApplyFilter(
            IQueryable<ActorRelation> query,
            string? filterText = null,
            Guid? fromActorId = null,
            Guid? toActorId = null,
            Guid? relationTypeId = null,
            bool? isActive = null,
            DateTime? validFromMin = null,
            DateTime? validFromMax = null,
            DateTime? validUntilMin = null,
            DateTime? validUntilMax = null)
        {
            return query
                    .WhereIf(!string.IsNullOrWhiteSpace(filterText), e => true)
                    .WhereIf(fromActorId.HasValue, e => e.FromActorId == fromActorId)
                    .WhereIf(toActorId.HasValue, e => e.ToActorId == toActorId)
                    .WhereIf(relationTypeId.HasValue, e => e.RelationTypeId == relationTypeId)
                    .WhereIf(isActive.HasValue, e => e.IsActive == isActive)
                    .WhereIf(validFromMin.HasValue, e => e.ValidFrom >= validFromMin!.Value)
                    .WhereIf(validFromMax.HasValue, e => e.ValidFrom <= validFromMax!.Value)
                    .WhereIf(validUntilMin.HasValue, e => e.ValidUntil >= validUntilMin!.Value)
                    .WhereIf(validUntilMax.HasValue, e => e.ValidUntil <= validUntilMax!.Value);
        }
    }
}