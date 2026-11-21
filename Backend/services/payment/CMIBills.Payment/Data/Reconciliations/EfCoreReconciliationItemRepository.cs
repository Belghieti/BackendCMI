using CMIBills.Payment.Entities.Reconciliations;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace CMIBills.Payment.Data.Reconciliations
{
    public class EfCoreReconciliationItemRepository
        : EfCoreRepository<PaymentDbContext, ReconciliationItem, Guid>, IReconciliationItemRepository
    {
        public EfCoreReconciliationItemRepository(IDbContextProvider<PaymentDbContext> dbContextProvider)
            : base(dbContextProvider)
        {
        }

        public async Task<List<ReconciliationItem>> GetListByBatchAsync(
            Guid batchId,
            CancellationToken cancellationToken = default)
        {
            return await (await GetQueryableAsync())
                .Where(x => x.BatchId == batchId)
                .OrderBy(x => x.CreationTime)
                .ToListAsync(cancellationToken);
        }

        public async Task<List<Guid>> GetIdsByBatchAsync(
            Guid batchId,
            CancellationToken cancellationToken = default)
        {
            return await (await GetQueryableAsync())
                .Where(x => x.BatchId == batchId)
                .OrderBy(x => x.CreationTime)
                .Select(x => x.Id)
                .ToListAsync(cancellationToken);
        }

        public async Task<(int Processed, int Accepted)> GetOutcomeCountsAsync(
            Guid batchId,
            CancellationToken cancellationToken = default)
        {
            var query = (await GetQueryableAsync()).Where(x => x.BatchId == batchId);

            var processed = await query.CountAsync(x => x.ProcessedAt != null, cancellationToken);
            var accepted = await query.CountAsync(x => x.ProcessedAt != null && x.Accepted, cancellationToken);

            return (processed, accepted);
        }

        public async Task<List<Guid>> GetRetryableIdsByBatchAsync(
            Guid batchId,
            int maxAttempts,
            CancellationToken cancellationToken = default)
        {
            return await (await GetQueryableAsync())
                .Where(x => x.BatchId == batchId && x.ProcessedAt == null && x.Attempts < maxAttempts)
                .OrderBy(x => x.CreationTime)
                .Select(x => x.Id)
                .ToListAsync(cancellationToken);
        }
    }
}
