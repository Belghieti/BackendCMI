using CMIBills.Payment.Entities.Reconciliations;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace CMIBills.Payment.Data.Reconciliations
{
    public interface IReconciliationItemRepository : IRepository<ReconciliationItem, Guid>
    {
        /// <summary>All items of a batch, in insertion order.</summary>
        Task<List<ReconciliationItem>> GetListByBatchAsync(
            Guid batchId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Ids of the items of a batch, in insertion order. The background job walks ids rather
        /// than entities so that each item can be (re)loaded inside its own unit of work.
        /// </summary>
        Task<List<Guid>> GetIdsByBatchAsync(
            Guid batchId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Recomputes the outcome counters of a batch from the persisted items, so that a re-run
        /// of the job cannot double-count anything.
        /// </summary>
        /// <remarks>
        /// "Processed" counts only elements that reached a FINAL outcome. Elements still retryable
        /// after a transient failure are deliberately not counted as processed - the batch closing
        /// logic turns that shortfall into rejects so nothing is silently dropped.
        /// </remarks>
        Task<(int Processed, int Accepted)> GetOutcomeCountsAsync(
            Guid batchId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Ids of the elements of a batch that have not reached a final outcome yet and still have
        /// attempts left. Used to retry transient failures inside the same run.
        /// </summary>
        Task<List<Guid>> GetRetryableIdsByBatchAsync(
            Guid batchId,
            int maxAttempts,
            CancellationToken cancellationToken = default);
    }
}
