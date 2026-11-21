using System.Collections.Generic;
using System.Threading.Tasks;
using CMIBills.Authentication.POS.Authorization;
using CMIBills.Payment.Receipts;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp.AspNetCore.Mvc;

namespace CMIBills.Payment.Controllers
{
    [Route("api/payment/{reference}/receipts")]
    public class ReceiptController : AbpControllerBase
    {
        private readonly IReceiptsAppService _receiptsAppService;

        public ReceiptController(IReceiptsAppService receiptsAppService)
        {
            _receiptsAppService = receiptsAppService;
        }

        /// <summary>
        /// Returns receipts (tickets) for a payment. Optionally filter by template (Porteur or Commercant).
        /// </summary>
        [HttpGet]
        [POSAuthorize]
        public async Task<List<ReceiptDto>> GetByPaymentReferenceAsync(string reference, [FromQuery] string? template = null)
        {
            return await _receiptsAppService.GetByPaymentReferenceAsync(reference, template);
        }
    }
}
