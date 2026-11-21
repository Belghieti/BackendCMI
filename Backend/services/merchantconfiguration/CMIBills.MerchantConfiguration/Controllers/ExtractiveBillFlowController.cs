using CMIBills.Authentication.POS.Authorization;
using CMIBills.MerchantConfiguration.Billers;
using CMIBills.MerchantConfiguration.Bills;
using CMIBills.MerchantConfiguration.Forms;
using CMIBills.MerchantConfiguration.MenuLines;
using CMIBills.MerchantConfiguration.Permissions;
using CMIBills.MerchantConfiguration.Services.Authorization;
using CMIBills.MerchantConfiguration.Services.Dtos.Billers;
using CMIBills.MerchantConfiguration.Services.Dtos.Bills;
using CMIBills.MerchantConfiguration.Services.Fatourati.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using POSAuthClient.Authorization;
using Volo.Abp;
using Volo.Abp.AspNetCore.Mvc;

namespace CMIBills.MerchantConfiguration.Controllers
{
    [Route("api/merchantconfiguration/extractive")]
    //[POSAuthorize]
    public class ExtractiveBillFlowController : AbpControllerBase
    {
        private readonly IBillsAppService _billsAppService;
        private readonly IBillersAppService _billersAppService;
        private readonly IFormsAppService _formsAppService;
        private readonly IConditionalAuthEnforcer _conditionalAuthEnforcer;

        public ExtractiveBillFlowController(
            IBillsAppService billsAppService,
            IBillersAppService billersAppService,
            IFormsAppService formsAppService,
            IConditionalAuthEnforcer conditionalAuthEnforcer)
        {
            _billsAppService = billsAppService;
            _billersAppService = billersAppService;
            _formsAppService = formsAppService;
            _conditionalAuthEnforcer = conditionalAuthEnforcer;
        }

        /// <summary>
        /// Get Fatourati billers based on operator, PDV, and terminal codes
        /// </summary>
        /// <param name="request">Request containing filtering criteria</param>
        /// <returns>List of Fatourati billers</returns>
        [HttpGet("billers")]
        [ConditionalPaymentAuth(MerchantConfigurationPermissions.Billers.Default)]
        public async Task<ActionResult<List<ListeCreancier>>> GetBillersAsync(GetBillersWithPaginationRequest request)
        {
            // Data-driven (PDV × EXTRACTIVE) auth enforcement — terminal baseline + conditional user.
            // OUTSIDE the try on purpose: AuthRequirementNotSatisfied is mapped to HTTP 401 by the
            // module and must not be swallowed into a 400 by the BusinessException catch below.
            await _conditionalAuthEnforcer.EnsureSatisfiedAsync(MenuLinePaymentModeCodes.Extractive);
            try
            {
                var billers = await _billersAppService.GetFatouratiBillersAsync(request);
                return Ok(billers);
            }
            catch (BusinessException ex)
            {
                // F-54: return the error code + a generic message + a trace id; never leak ex.Message / ex.Data.
                return BadRequest(new { error = new { code = ex.Code, message = "Une erreur est survenue lors du traitement de la demande.", traceId = HttpContext.TraceIdentifier } });
            }
        }

        /// <summary>
        /// Get Fatourati bills based on filtering criteria
        /// </summary>
        /// <param name="request">Request containing bill filtering criteria</param>
        /// <returns>List of Fatourati bills</returns>
        [HttpGet("bills")]
        [ConditionalPaymentAuth(MerchantConfigurationPermissions.Bills.Default)]
        public async Task<ActionResult<List<ListeCreance>>> GetBillsAsync(GetBillsWithPaginationRequest request)
        {
            // Data-driven (PDV × EXTRACTIVE) auth enforcement — outside the try so the 401 is not
            // swallowed into a 400 by the BusinessException catch below.
            await _conditionalAuthEnforcer.EnsureSatisfiedAsync(MenuLinePaymentModeCodes.Extractive);
            try
            {
                var bills = await _billsAppService.GetFatouratiBillsAsync(request);
                return Ok(bills);
            }
            catch (BusinessException ex)
            {
                // F-54: return the error code + a generic message + a trace id; never leak ex.Message / ex.Data.
                return BadRequest(new { error = new { code = ex.Code, message = "Une erreur est survenue lors du traitement de la demande.", traceId = HttpContext.TraceIdentifier } });
            }
        }

        /// <summary>
        /// Get Fatourati forms for bill payment
        /// </summary>
        /// <param name="request">Forms request containing required parameters</param>
        /// <returns>Fatourati forms response</returns>
        [HttpGet("forms")]
        [ConditionalPaymentAuth(MerchantConfigurationPermissions.Forms.Default)]
        public async Task<ActionResult<GetFormsResponse>> GetFormsAsync(FormsRequest request)
        {
            // Data-driven (PDV × EXTRACTIVE) auth enforcement — outside the try so the 401 is not
            // swallowed into a 400 by the BusinessException catch below.
            await _conditionalAuthEnforcer.EnsureSatisfiedAsync(MenuLinePaymentModeCodes.Extractive);
            try
            {
                var forms = await _formsAppService.GetFatouratiFormsAsync(request);
                return Ok(forms);
            }
            catch (BusinessException ex)
            {
                // F-54: return the error code + a generic message + a trace id; never leak ex.Message / ex.Data.
                return BadRequest(new { error = new { code = ex.Code, message = "Une erreur est survenue lors du traitement de la demande.", traceId = HttpContext.TraceIdentifier } });
            }
        }
    }
}
