using CMIBills.Authentication.POS.Authorization;
using CMIBills.Payment.Enums.Payments;
using CMIBills.Payment.PaymentMethods;
using CMIBills.Payment.Payments;
using CMIBills.Payment.Receipts;
using CMIBills.Payment.Permissions;
using CMIBills.Payment.Services.Dtos.HttpCommunications.Fatourati;
using CMIBills.Payment.Services.Dtos.Payments;
using CMIBills.Payment.Services.PaymentProcessing;
using IdentityModel.OidcClient;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using POSAuthClient.Authorization;
using Volo.Abp.Application.Dtos;
using Volo.Abp.AspNetCore.Mvc;

namespace CMIBills.Payment.Controllers
{
    [Route("api/payment")]
    public class PaymentController : AbpControllerBase
    {
        private readonly IPaymentsAppService _paymentAppService;
        private readonly IPaymentProcessingService _paymentProcessingService;

        public PaymentController(IPaymentsAppService paymentAppService, IPaymentProcessingService paymentProcessingService)
        {
            _paymentAppService = paymentAppService;
            _paymentProcessingService = paymentProcessingService;
        }

        /// <summary>
        /// Initiates a new payment process from an external platform.
        /// </summary>
        /// <param name="input">The initial details of the transaction.</param>
        /// <returns>A reference for the payment and whether a method selection is needed.</returns>
        [HttpPost("initiate")]
        [Authorize("CmiPayment")]
        [IgnoreAntiforgeryToken]
        public async Task<InitiatePaymentResultDto> InitiatePaymentAsync([FromBody] InitiatePaymentDto input)
        {
            return await _paymentAppService.InitiatePaymentAsync(input);
        }

        /// <summary>
        /// Called by the TPE after the user has selected a payment method (in a multi-method scenario).
        /// </summary>
        /// <param name="reference">The unique reference for the payment.</param>
        /// <param name="methodCode">The code of the method selected by the user (e.g., "paymentCard").</param>
        /// <param name="terminalCode">
        /// E7/S7.4 — optional query parameter echoing the terminal code the MethodSelection push carried.
        /// A multi-merchant box receives every merchant's messages on one topic, so this names the one it
        /// is answering for. The route and both existing segments are unchanged; a client that omits it
        /// gets exactly the behaviour it had before.
        /// </param>
        /// <returns>The full, updated payment details needed to proceed.</returns>
        [HttpGet("{reference}/details/{methodCode}")]
        [POSAuthorize]
        public async Task<GetImpayesResponse> GetPaymentDetailsAsync(
            string reference,
            string methodCode,
            [FromQuery] string terminalCode = null)
        {
            return await _paymentAppService.GetPaymentDetailsAsync(reference, methodCode, terminalCode);
        }

        /// <summary>
        /// Receives the final status of a payment from the TPE after processing.
        /// </summary>
        /// <param name="input">The confirmation details, including success/failure status.</param>
        [HttpPost("confirm")]
        [POSAuthorize]
        [IgnoreAntiforgeryToken]
        public async Task<PaymentConfirmationResultDto> ConfirmPaymentAsync([FromBody] UpdatePaymentStatusDto input)
        {
            return await _paymentAppService.UpdatePaymentStatusAsync(input, PaymentOperationType.Confirmation);
        }

        [HttpPost("cancel-from-tpe")]
        [RequireDualAuth(PaymentPermissions.Payments.Delete)]
        [IgnoreAntiforgeryToken]
        public async Task<PaymentConfirmationResultDto> CancelFromTpeAsync([FromBody] TpeCancelRequestDto input)
        {
            return await _paymentAppService.CancelFromTpeAsync(input);
        }

        /// <summary>
        /// An endpoint for monitoring or debugging to check the current status of a payment.
        /// </summary>
        /// <param name="reference">The unique reference for the payment.</param>
        /// <returns>The current status of the payment.</returns>
        [HttpGet("{reference}/status")]
        [POSAuthorize]
        public async Task<PaymentStatusDto> GetPaymentStatusAsync(string reference)
        {
            return await _paymentAppService.GetPaymentStatusAsync(reference);
        }


        /// <summary>
        /// An endpoint for returning the detailes by reference.
        /// </summary>
        /// <param name="reference">The unique reference for the payment.</param>
        /// <returns>The payment.</returns>
        [HttpGet("{reference}")]
        [POSAuthorize]
        public async Task<PaymentHistoryDto> GetPaymentByReferenceAsync(string reference)
        {
            return await _paymentAppService.GetPaymentByReferenceAsync(reference);
        }


        /// <summary>
        /// Gets payment history for a specific terminal with pagination and filtering options
        /// </summary>
        /// <param name="input">Pagination and filtering parameters</param>
        /// <returns>A paginated list of payment history</returns>
        [HttpGet("history")]
        [RequireDualAuth(PaymentPermissions.Payments.Default)]
        public async Task<PagedResultDto<PaymentHistoryDto>> GetPaymentHistoryAsync(
            [FromQuery] GetPaymentHistoryInput input)
        {
            return await _paymentAppService.GetPaymentHistoryAsync(input);
        }




        /// <summary>
        /// API de récupération de la dernière créance from fatourati
        /// </summary>

        [HttpGet("last-bill-fatourati")]
        [POSAuthorize]
        [IgnoreAntiforgeryToken]
        public async Task<PaymentHistoryDto> RetrieveLastBillFatouratiAsync([FromQuery] string terminalCode = null)
        {
            // E8/S8.2 — optional, and the standalone fleet keeps sending nothing. A HOST must name the
            // merchant it is pulling for; the app service refuses a box that names none.
            return await _paymentAppService.RetrieveLastBillFatouratiAsync(terminalCode);
        }


        /// <summary>
        /// Cancels a transaction from the backoffice/web history.
        /// Triggers Fatourati annulation and pushes cancellation to TPE for card payments.
        /// </summary>
        [HttpPost("cancel-from-backoffice")]
        [Authorize(PaymentPermissions.Payments.Default)]
        [IgnoreAntiforgeryToken]
        public async Task<PaymentConfirmationResultDto> CancelFromBackofficeAsync([FromBody] BackofficeCancelRequestDto input)
        {
            return await _paymentAppService.CancelFromBackofficeAsync(input);
        }

        /// <summary>
        /// Annule une opération initiée depuis le SI créancier via PUSH TPE
        /// </summary>
        /// <param name="request">Référence de l'opération à annuler</param>
        /// <returns>Résultat de l'annulation</returns>
        [HttpPost("cancel")]
        [Authorize("CmiPayment")]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> CancelPaymentAsync([FromBody] PushCancelRequestDto request)
        {
            var result = await _paymentAppService.CancelPaymentAsync(request);
            return result.Code switch
            {
                "200" => Ok(result),
                "404" => NotFound(result),
                "500" => StatusCode(500, result),
                _ => StatusCode(500, result)
            };
        }

        /// <summary>
        /// Notifie le TPE du statut d'une transaction initiée par le TPE et payée via Multicanal
        /// </summary>
        /// <param name="input">Données de notification de statut</param>
        /// <returns>Accusé de réception</returns>
        [HttpPost("notify-status")]
        [Authorize("CmiPayment")]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> NotifyPaymentStatusAsync([FromBody] NotifyPaymentStatusDto input)
        {
            var result = await _paymentAppService.NotifyPaymentStatusAsync(input);

            return result.Code switch
            {
                "200" => Ok(result),
                "404" => NotFound(result),
                "500" => StatusCode(500, result),
                _ => StatusCode(500, result)
            };
        }

        /// <summary>
        /// API de récupération de la dernière créance exposée par l'agrégateur
        /// </summary>

        [HttpPost("last-bill")]
        [Authorize("CmiPayment")]
        [IgnoreAntiforgeryToken]
        public async Task<LastBillResponseDto> RetrieveLastBillAsync([FromBody] LastBillRequestDto input)
        {
            return await _paymentAppService.RetrieveLastBillAsync(input);
        }


        /// <summary>
        /// Gets the QR code for a payment by its reference.
        /// </summary>
        /// <param name="reference">The unique payment reference.</param>
        /// <returns>The QR code as a Base64 string or URL.</returns>
        [HttpGet("{reference}/qr-code")]
        [POSAuthorize]
        public async Task<ActionResult<PaymentQrCodeDto>> GetPaymentQrCodeAsync(string reference)
        {
            var qrCode = await _paymentAppService.GetPaymentQrCodeAsync(reference);
            if (qrCode == null)
            {
                return NotFound($"QR code for payment reference '{reference}' not found.");
            }
            return Ok(qrCode);
        }


        [HttpPost("{reference}/sync-fatourati-status")]
        [RequireDualAuth(PaymentPermissions.Payments.Default)]
        [IgnoreAntiforgeryToken]
        public async Task<PaymentStatusSyncResultDto> CheckPaymentStatusAsync(string reference)
        {
            return await _paymentAppService.CheckPaymentStatusAsync(reference);
        }

        /// <summary>
        /// Called by TPE after successfully cancelling monetique transaction via App2App.
        /// Handles the final state update (Reversal or Void).
        /// </summary>
        [HttpPost("confirm-a2a-cancellation")]
        [POSAuthorize]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> ConfirmMonetiqueCancellationAsync([FromBody] ConfirmA2ACancellationRequest input)
        {
            await _paymentProcessingService.ConfirmMonetiqueCancellationAsync(input);
            return Ok();
        }
    }
}