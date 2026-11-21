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

namespace CMIBills.MerchantConfiguration.FatouratiSystemKeys
{
    public abstract class EfCoreFatouratiSystemKeyRepositoryBase : EfCoreRepository<MerchantConfigurationDbContext, FatouratiSystemKey, Guid>
    {
        public EfCoreFatouratiSystemKeyRepositoryBase(IDbContextProvider<MerchantConfigurationDbContext> dbContextProvider)
            : base(dbContextProvider)
        {
        }

        public virtual async Task<List<FatouratiSystemKey>> GetListAsync(
            string? filterText = null,
            string? aquereurID = null,
            string? typeCanal = null,
            string? modeID = null,
            bool? isActive = null,
            string? sorting = null,
            int maxResultCount = int.MaxValue,
            int skipCount = 0,
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter((await GetQueryableAsync()), filterText, aquereurID, typeCanal, modeID, isActive);
            query = query.OrderBy(CMIBills.MerchantConfiguration.Security.SortingSanitizer.Sanitize(sorting, FatouratiSystemKeyConsts.GetDefaultSorting(false))); // F-22
            return await query.PageBy(skipCount, maxResultCount).ToListAsync(GetCancellationToken(cancellationToken));
        }

        public virtual async Task<long> GetCountAsync(
            string? filterText = null,
            string? aquereurID = null,
            string? typeCanal = null,
            string? modeID = null,
            bool? isActive = null,
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter((await GetDbSetAsync()), filterText, aquereurID, typeCanal, modeID, isActive);
            return await query.LongCountAsync(GetCancellationToken(cancellationToken));
        }

        public virtual async Task<FatouratiSystemKey?> FindByTripletAsync(
            string aquereurID,
            string typeCanal,
            string modeID,
            CancellationToken cancellationToken = default)
        {
            var query = await GetQueryableAsync();
            return await query.FirstOrDefaultAsync(
                e => e.AquereurID == aquereurID && e.TypeCanal == typeCanal && e.ModeID == modeID,
                GetCancellationToken(cancellationToken));
        }

        protected virtual IQueryable<FatouratiSystemKey> ApplyFilter(
            IQueryable<FatouratiSystemKey> query,
            string? filterText = null,
            string? aquereurID = null,
            string? typeCanal = null,
            string? modeID = null,
            bool? isActive = null)
        {
            return query
                .WhereIf(!string.IsNullOrWhiteSpace(filterText), e =>
                    e.AquereurID.Contains(filterText!) ||
                    e.TypeCanal.Contains(filterText!) ||
                    e.ModeID.Contains(filterText!) ||
                    (e.Label != null && e.Label.Contains(filterText!)))
                .WhereIf(!string.IsNullOrWhiteSpace(aquereurID), e => e.AquereurID == aquereurID)
                .WhereIf(!string.IsNullOrWhiteSpace(typeCanal), e => e.TypeCanal == typeCanal)
                .WhereIf(!string.IsNullOrWhiteSpace(modeID), e => e.ModeID == modeID)
                .WhereIf(isActive.HasValue, e => e.IsActive == isActive);
        }
    }
}
