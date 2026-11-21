using CMIBills.Payment.Services.Dtos.Reconciliations;
using System;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;

namespace CMIBills.Payment.Services.Reconciliations
{
    /// <summary>
    /// Reconciliation of a CMI remise. This is a stand-alone feature: it is NOT a refund flow
    /// and it is allowed to move a payment to ANY status.
    /// </summary>
    public interface IReconciliationAppService
    {
        /// <summary>
        /// Persists the remise and queues it for background processing. Returns immediately:
        /// the items are never processed inline, so a large remise cannot time out the request.
        /// </summary>
        Task<ReconciliationAcceptedResultDto> SubmitAsync(ReconciliationRequestDto input);

        /// <summary>
        /// Returns the full report of a batch, including the per-item outcome.
        /// </summary>
        Task<ReconciliationReportDto> GetReportAsync(Guid batchId);

        /// <summary>
        /// Returns a paged list of batches.
        /// </summary>
        Task<PagedResultDto<ReconciliationBatchDto>> GetBatchesAsync(GetReconciliationBatchesInput input);
    }
}
