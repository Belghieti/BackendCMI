using CMIBills.Authentication.POS.Authorization;
using CMIBills.Payment.Payments;
using CMIBills.Payment.Permissions;
using CMIBills.Payment.Services.Dtos.HttpCommunications.Fatourati;
using CMIBills.Payment.Services.Dtos.Payments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Org.BouncyCastle.Utilities.Zlib;
using POSAuthClient.Authorization;
using Volo.Abp.AspNetCore.Mvc;
using Volo.Abp.Users;

namespace CMIBills.Payment.Controllers
{
    [Route("api/payment/declarative")]
    [IgnoreAntiforgeryToken]
    public class DeclarativeBillFlowController : AbpControllerBase
    {
        private readonly IPaymentsAppService _paymentAppService;
        private readonly ICurrentUser _currentUser;

        public DeclarativeBillFlowController(IPaymentsAppService paymentAppService, ICurrentUser currentUser)
        {
            _currentUser = currentUser;
            _paymentAppService = paymentAppService;
        }

        [HttpPost("declare-payment")]
        [ConditionalPaymentAuth(PaymentPermissions.Payments.Create)]
        public async Task<PaymentHistoryDto> DeclarePaymentAsync([FromBody] DeclarePaymentRequest request)
        {
            return await _paymentAppService.DeclarePaymentAsync(request);
        }
    }
}
