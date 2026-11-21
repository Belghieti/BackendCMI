using CMIBills.MerchantConfiguration.Enums;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Dynamic.Core;
using System.Threading;
using System.Threading.Tasks;

namespace CMIBills.MerchantConfiguration.ActorMenuLines
{
    public partial class EfCoreActorMenuLineRepository
    {
        // W3 list-scoping ④ overloads. Reuse the generated ApplyFilter, then push the actor-scope narrowing down as
        // a SQL IN (ActorId ∈ actorScope) so paging/sorting still happen in the database. A null actorScope leaves
        // the query unscoped (WhereIf skips it), so callers can pass a nullable scope uniformly.
        public virtual async Task<List<ActorMenuLine>> GetListAsync(
            IReadOnlyCollection<Guid>? actorScope,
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
            query = query.WhereIf(actorScope != null, e => actorScope!.Contains(e.ActorId));
            query = query.OrderBy(string.IsNullOrWhiteSpace(sorting) ? ActorMenuLineConsts.GetDefaultSorting(false) : sorting);
            return await query.PageBy(skipCount, maxResultCount).ToListAsync(GetCancellationToken(cancellationToken));
        }

        public virtual async Task<long> GetCountAsync(
            IReadOnlyCollection<Guid>? actorScope,
            string? filterText = null,
            Guid? actorId = null,
            int? menuLineId = null,
            bool? isEnabled = null,
            ActorType? actorType = null,
            Guid? actorTypeId = null,
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter(await GetDbSetAsync(), filterText, actorId, menuLineId, isEnabled, actorType, actorTypeId);
            query = query.WhereIf(actorScope != null, e => actorScope!.Contains(e.ActorId));
            return await query.LongCountAsync(GetCancellationToken(cancellationToken));
        }
    }
}
