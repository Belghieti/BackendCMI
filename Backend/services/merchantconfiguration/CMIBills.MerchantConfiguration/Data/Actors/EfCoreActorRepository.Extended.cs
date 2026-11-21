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
    public class EfCoreActorRepository : EfCoreActorRepositoryBase, IActorRepository
    {
        public EfCoreActorRepository(IDbContextProvider<MerchantConfigurationDbContext> dbContextProvider)
            : base(dbContextProvider)
        {
        }

        public virtual async Task<List<Actor>> GetListByIdsAsync(
            List<Guid> actorIds,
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
            if (actorIds == null || actorIds.Count == 0)
            {
                return new List<Actor>();
            }

            var query = ApplyFilter((await GetQueryableAsync()), filterText, name, code, description, isActive, actorTypeId);

            // Filter by list of IDs
            query = query.Where(a => actorIds.Contains(a.Id));

            query = query.OrderBy(string.IsNullOrWhiteSpace(sorting) ? ActorConsts.GetDefaultSorting(false) : sorting);

            return await query.PageBy(skipCount, maxResultCount).ToListAsync(cancellationToken);
        }

        public virtual async Task<long> GetCountByIdsAsync(
            List<Guid> actorIds,
            string? filterText = null,
            string? name = null,
            string? code = null,
            string? description = null,
            bool? isActive = null,
            Guid? actorTypeId = null,
            CancellationToken cancellationToken = default)
        {
            if (actorIds == null || actorIds.Count == 0)
            {
                return 0;
            }

            var query = ApplyFilter((await GetDbSetAsync()), filterText, name, code, description, isActive, actorTypeId);

            query = query.Where(a => actorIds.Contains(a.Id));

            return await query.LongCountAsync(GetCancellationToken(cancellationToken));
        }

    }
}