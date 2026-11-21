using CMIBills.Payment.Enums.Reconciliations;
using System;
using Volo.Abp.Application.Dtos;

namespace CMIBills.Payment.Services.Dtos.Reconciliations
{
    /// <summary>
    /// Filter for GET /api/payment/reconciliation?businessDate=&amp;state=&amp;skip=&amp;take=.
    /// </summary>
    /// <remarks>
    /// "skip"/"take" are the names published in the frozen spec; they are bound onto ABP's
    /// standard <see cref="PagedAndSortedResultRequestDto"/> paging properties
    /// (SkipCount / MaxResultCount) so the solution keeps a single paging convention.
    /// </remarks>
    public class GetReconciliationBatchesInput : PagedAndSortedResultRequestDto
    {
        public DateTime? BusinessDate { get; set; }

        public ReconciliationBatchState? State { get; set; }
    }
}
