using CMIBills.Payment.Entities.Reconciliations;
using CMIBills.Payment.Enums.Reconciliations;
using CMIBills.Payment.Reconciliations;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Dynamic.Core;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace CMIBills.Payment.Data.Reconciliations
{
    public class EfCoreReconciliationBatchRepository
        : EfCoreRepository<PaymentDbContext, ReconciliationBatch, Guid>, IReconciliationBatchRepository
    {
        public EfCoreReconciliationBatchRepository(IDbContextProvider<PaymentDbContext> dbContextProvider)
            : base(dbContextProvider)
        {
        }

        public async Task<List<ReconciliationBatch>> GetListAsync(
            DateTime? businessDate = null,
            ReconciliationBatchState? state = null,
            string? sorting = null,
            int maxResultCount = int.MaxValue,
            int skipCount = 0,
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter(await GetQueryableAsync(), businessDate, state);

            return await query
                .OrderBy(string.IsNullOrWhiteSpace(sorting) ? ReconciliationConsts.GetDefaultSorting(false) : sorting)
                .PageBy(skipCount, maxResultCount)
                .ToListAsync(cancellationToken);
        }

        public async Task<long> GetCountAsync(
            DateTime? businessDate = null,
            ReconciliationBatchState? state = null,
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter(await GetQueryableAsync(), businessDate, state);

            return await query.LongCountAsync(cancellationToken);
        }

        private static IQueryable<ReconciliationBatch> ApplyFilter(
            IQueryable<ReconciliationBatch> query,
            DateTime? businessDate,
            ReconciliationBatchState? state)
        {
            return query
                .WhereIf(businessDate.HasValue, x => x.BusinessDate == businessDate!.Value.Date)
                .WhereIf(state.HasValue, x => x.State == state!.Value);
        }
    }
}
