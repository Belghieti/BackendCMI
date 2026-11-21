using CMIBills.MerchantConfiguration.ActorMenuLines;
using CMIBills.MerchantConfiguration.Data;
using CMIBills.MerchantConfiguration.Enums;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Dynamic.Core;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace CMIBills.MerchantConfiguration.ActorMenuLines
{
    public partial class EfCoreActorMenuLineRepository
        : EfCoreRepository<MerchantConfigurationDbContext, ActorMenuLine, Guid>, IActorMenuLineRepository
    {
        public EfCoreActorMenuLineRepository(IDbContextProvider<MerchantConfigurationDbContext> dbContextProvider)
            : base(dbContextProvider)
        {
        }

        public virtual async Task<List<ActorMenuLine>> GetListAsync(
            string? filterText = null,
            Guid? actorId = null,
            int? menuLineId = null,
            bool? isEnabled = null,
            ActorType? actorType = null,
            Guid? actorTypeId = null,
            string? sorting = null,
            int maxResultCount = int.MaxValue,
            int skipCount = 0,
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter(await GetQueryableAsync(), filterText, actorId, menuLineId, isEnabled, actorType, actorTypeId);
            query = query.OrderBy(string.IsNullOrWhiteSpace(sorting) ? ActorMenuLineConsts.GetDefaultSorting(false) : sorting);
            return await query.PageBy(skipCount, maxResultCount).ToListAsync(GetCancellationToken(cancellationToken));
        }

        public virtual async Task<long> GetCountAsync(
            string? filterText = null,
            Guid? actorId = null,
            int? menuLineId = null,
            bool? isEnabled = null,
            ActorType? actorType = null,
            Guid? actorTypeId = null,
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter(await GetDbSetAsync(), filterText, actorId, menuLineId, isEnabled, actorType, actorTypeId);
            return await query.LongCountAsync(GetCancellationToken(cancellationToken));
        }

        public virtual async Task<List<ActorMenuLine>> GetOverridesByActorAsync(
            Guid actorId,
            CancellationToken cancellationToken = default)
        {
            var dbSet = await GetDbSetAsync();
            return await dbSet
                .Where(x => x.ActorId == actorId)
                .ToListAsync(GetCancellationToken(cancellationToken));
        }

        protected virtual IQueryable<ActorMenuLine> ApplyFilter(
            IQueryable<ActorMenuLine> query,
            string? filterText = null,
            Guid? actorId = null,
            int? menuLineId = null,
            bool? isEnabled = null,
            ActorType? actorType = null,
            Guid? actorTypeId = null)
        {
            return query
                .WhereIf(actorId.HasValue, e => e.ActorId == actorId!.Value)
                .WhereIf(menuLineId.HasValue, e => e.MenuLineId == menuLineId!.Value)
                .WhereIf(isEnabled.HasValue, e => e.IsEnabled == isEnabled!.Value)
                .WhereIf(actorType.HasValue, e => e.ActorType == actorType!.Value)
                .WhereIf(actorTypeId.HasValue, e => e.ActorTypeId == actorTypeId!.Value);
        }
    }
}
