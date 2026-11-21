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

namespace CMIBills.MerchantConfiguration.Bills
{
    public class EfCoreBillRepository : EfCoreBillRepositoryBase, IBillRepository
    {
        public EfCoreBillRepository(IDbContextProvider<MerchantConfigurationDbContext> dbContextProvider)
            : base(dbContextProvider)
        {
        }

        public async Task<List<Bill>> GetBillsByBillerIdsAsync(
            IEnumerable<Guid> billerIds,
            CancellationToken cancellationToken = default)
        {
            var dbSet = await GetDbSetAsync();
            return await dbSet
                .Where(b => billerIds.Contains(b.BillerId))
                .ToListAsync(cancellationToken);
        }

        public async Task<IQueryable<Bill>> GetBillsByBillerIdsQueryableAsync(
            IEnumerable<Guid> billerIds)
        {
            return (await GetQueryableAsync())
                .Where(b => billerIds.Contains(b.BillerId));
        }

        // W3 list-scoping overloads. Reuse the generated ApplyFilter for the user-supplied filters, then narrow to
        // the caller's accessible billers: BillerId ∈ billerScope, pushed down as SQL so paging/sorting stay in the
        // database. billerScope is the caller's operator-derived biller entity id set (never null/empty here — the
        // app service returns an empty page WITHOUT calling these when the scope resolves to no billers).
        public virtual async Task<List<Bill>> GetListAsync(
            IReadOnlyCollection<Guid> billerScope,
            string? filterText = null,
            Guid? billerId = null,
            string? reference = null,
            string? externalReference = null,
            string? name = null,
            string? description = null,
            string? category = null,
            string? currency = null,
            string? priority = null,
            string? status = null,
            string? ftouratiId = null,
            DateTime? syncDateMin = null,
            DateTime? syncDateMax = null,
            bool? isActive = null,
            string? notes = null,
            string? sorting = null,
            int maxResultCount = int.MaxValue,
            int skipCount = 0,
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter((await GetQueryableAsync()), filterText, billerId, reference, externalReference, name, description, category, currency, priority, status, ftouratiId, syncDateMin, syncDateMax, isActive, notes);
            query = query.Where(e => billerScope.Contains(e.BillerId));
            query = query.OrderBy(string.IsNullOrWhiteSpace(sorting) ? BillConsts.GetDefaultSorting(false) : sorting);
            return await query.PageBy(skipCount, maxResultCount).ToListAsync(GetCancellationToken(cancellationToken));
        }

        public virtual async Task<long> GetCountAsync(
            IReadOnlyCollection<Guid> billerScope,
            string? filterText = null,
            Guid? billerId = null,
            string? reference = null,
            string? externalReference = null,
            string? name = null,
            string? description = null,
            string? category = null,
            string? currency = null,
            string? priority = null,
            string? status = null,
            string? ftouratiId = null,
            DateTime? syncDateMin = null,
            DateTime? syncDateMax = null,
            bool? isActive = null,
            string? notes = null,
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter((await GetDbSetAsync()), filterText, billerId, reference, externalReference, name, description, category, currency, priority, status, ftouratiId, syncDateMin, syncDateMax, isActive, notes);
            query = query.Where(e => billerScope.Contains(e.BillerId));
            return await query.LongCountAsync(GetCancellationToken(cancellationToken));
        }

    }
}