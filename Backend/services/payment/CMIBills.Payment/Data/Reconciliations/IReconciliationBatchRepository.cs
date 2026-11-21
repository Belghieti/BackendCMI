using CMIBills.Payment.Entities.Reconciliations;
using CMIBills.Payment.Enums.Reconciliations;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace CMIBills.Payment.Data.Reconciliations
{
    public interface IReconciliationBatchRepository : IRepository<ReconciliationBatch, Guid>
    {
        Task<List<ReconciliationBatch>> GetListAsync(
            DateTime? businessDate = null,
            ReconciliationBatchState? state = null,
            string? sorting = null,
            int maxResultCount = int.MaxValue,
            int skipCount = 0,
            CancellationToken cancellationToken = default);

        Task<long> GetCountAsync(
            DateTime? businessDate = null,
            ReconciliationBatchState? state = null,
            CancellationToken cancellationToken = default);
    }
}
