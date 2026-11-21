using CMIBills.Payment.Enums.Reconciliations;
using CMIBills.Payment.Services.Dtos.Reconciliations;
using CMIBills.Payment.Services.Reconciliations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.AspNetCore.Mvc;

namespace CMIBills.Payment.Controllers
{
    /// <summary>
    /// Reconciliation of a CMI remise. Deliberately a separate controller from
    /// <see cref="RefundController"/>: this is NOT a refund feature and it can set ANY payment
    /// status.
    /// </summary>
    [Route("api/payment/reconciliation")]
    [IgnoreAntiforgeryToken]
    public class ReconciliationController : AbpControllerBase
    {
        private readonly IReconciliationAppService _reconciliationAppService;

        public ReconciliationController(IReconciliationAppService reconciliationAppService)
        {
            _reconciliationAppService = reconciliationAppService;
        }

        /// <summary>
        /// Submits a remise. The elements are persisted and queued, never processed inline, so a
        /// large remise cannot time out the request.
        /// </summary>
        /// <param name="input">The remise: an optional business date, an optional CMI batch reference, and 1 to 1000 elements.</param>
        /// <returns>202 Accepted with the batch id and where to poll the report.</returns>
        [HttpPost]
        [Authorize("CmiPayment")]
        [ProducesResponseType(typeof(ReconciliationAcceptedResultDto), StatusCodes.Status202Accepted)]
        public async Task<ActionResult<ReconciliationAcceptedResultDto>> SubmitAsync(
            [FromBody] ReconciliationRequestDto input)
        {
            var result = await _reconciliationAppService.SubmitAsync(input);

            return Accepted(result.ReportUrl, result);
        }

        /// <summary>
        /// Returns the report of a batch, including the per-element outcome.
        /// </summary>
        /// <param name="batchId">The batch id returned at submission.</param>
        [HttpGet("{batchId}")]
        [Authorize("CmiPayment")]
        public async Task<ReconciliationReportDto> GetReportAsync(Guid batchId)
        {
            return await _reconciliationAppService.GetReportAsync(batchId);
        }

        /// <summary>
        /// Returns a paged list of batches.
        /// </summary>
        /// <remarks>
        /// "skip"/"take" are the query names published in the frozen spec; they are mapped onto the
        /// solution's standard paging convention (SkipCount / MaxResultCount) behind the scenes.
        /// </remarks>
        [HttpGet]
        [Authorize("CmiPayment")]
        public async Task<PagedResultDto<ReconciliationBatchDto>> GetListAsync(
            [FromQuery] DateTime? businessDate = null,
            [FromQuery] ReconciliationBatchState? state = null,
            [FromQuery] int skip = 0,
            [FromQuery] int take = 10)
        {
            return await _reconciliationAppService.GetBatchesAsync(new GetReconciliationBatchesInput
            {
                BusinessDate = businessDate,
                State = state,
                SkipCount = skip,
                MaxResultCount = take
            });
        }
    }
}
