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

namespace CMIBills.MerchantConfiguration.Actors
{
    public abstract class EfCoreActorRepositoryBase : EfCoreRepository<MerchantConfigurationDbContext, Actor, Guid>
    {
        public EfCoreActorRepositoryBase(IDbContextProvider<MerchantConfigurationDbContext> dbContextProvider)
            : base(dbContextProvider)
        {

        }

        public virtual async Task<List<Actor>> GetListAsync(
            string? filterText = null,
            string? name = null,
            string? code = null,
            string? description = null,
            bool? isActive = null,
            Guid? actorTypeId = null,
            string? sorting = null,
            int maxResultCount = int.MaxValue,
            int skipCount = 0,
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter((await GetQueryableAsync()), filterText, name, code, description, isActive, actorTypeId);
            query = query.OrderBy(string.IsNullOrWhiteSpace(sorting) ? ActorConsts.GetDefaultSorting(false) : sorting);
            return await query.PageBy(skipCount, maxResultCount).ToListAsync(cancellationToken);
        }

        public virtual async Task<long> GetCountAsync(
            string? filterText = null,
            string? name = null,
            string? code = null,
            string? description = null,
            bool? isActive = null,
            Guid? actorTypeId = null,
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter((await GetDbSetAsync()), filterText, name, code, description, isActive, actorTypeId);
            return await query.LongCountAsync(GetCancellationToken(cancellationToken));
        }

        protected virtual IQueryable<Actor> ApplyFilter(
            IQueryable<Actor> query,
            string? filterText = null,
            string? name = null,
            string? code = null,
            string? description = null,
            bool? isActive = null,
            Guid? actorTypeId = null)
        {
            return query
                    .WhereIf(!string.IsNullOrWhiteSpace(filterText), e => e.Name!.Contains(filterText!) || e.Code!.Contains(filterText!) || e.Description!.Contains(filterText!))
                    .WhereIf(!string.IsNullOrWhiteSpace(name), e => e.Name.Contains(name))
                    .WhereIf(!string.IsNullOrWhiteSpace(code), e => e.Code.Contains(code))
                    .WhereIf(!string.IsNullOrWhiteSpace(description), e => e.Description.Contains(description))
                    .WhereIf(isActive.HasValue, e => e.IsActive == isActive)
                    .WhereIf(actorTypeId.HasValue, e => e.ActorTypeId == actorTypeId);
        }
    }
}