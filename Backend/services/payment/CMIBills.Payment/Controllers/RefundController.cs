using CMIBills.Payment.Refunds;
using CMIBills.Payment.Services.Dtos.Notifications;
using CMIBills.Payment.Services.Dtos.Refunds;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;
using Volo.Abp.AspNetCore.Mvc;

namespace CMIBills.Payment.Controllers
{

    [Route("api/payment/refunds")]
    [IgnoreAntiforgeryToken]
    public class RefundController : AbpControllerBase
    {
        private readonly IRefundsAppService _refundsAppService;

        public RefundController(IRefundsAppService refundsAppService)
        {
            _refundsAppService = refundsAppService;
        }

        /// <summary>
        /// Records a refund CMI has already executed on its side. CMI is only notifying us, so the
        /// refund is never refused on state grounds; the payment then follows the refund's real
        /// outcome. Replaying the same notification returns the existing result.
        /// </summary>
        /// <param name="input">The refund notification element.</param>
        [HttpPost("notify")]
        [Authorize("CmiPayment")]
        public async Task<RefundNotificationResultDto> ProcessRefundNotification([FromBody] NotificationElementDto input)
        {
            return await _refundsAppService.ProcessRefundNotificationAsync(input);
        }
    }
}
