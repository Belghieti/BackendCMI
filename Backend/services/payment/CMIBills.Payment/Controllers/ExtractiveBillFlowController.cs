using CMIBills.Authentication.POS.Authorization;
using CMIBills.Payment.ActorPaymentMethods;
using CMIBills.Payment.PaymentMethods;
using CMIBills.Payment.Payments;
using CMIBills.Payment.Permissions;
using CMIBills.Payment.Services.Dtos.HttpCommunications.Fatourati;
using CMIBills.Payment.Services.Dtos.Payments;
using Microsoft.AspNetCore.Mvc;
using POSAuthClient.Authorization;
using Volo.Abp;
using Volo.Abp.AspNetCore.Mvc;
using Volo.Abp.Users;

namespace CMIBills.Payment.Controllers
{
    [Route("api/payment/extractive")]
    //[POSAuthorize]
    [IgnoreAntiforgeryToken]
    public class ExtractiveBillFlowController: AbpControllerBase
    {
        private readonly IPaymentsAppService _paymentAppService;
        private readonly IActorPaymentMethodsAppService _actorPaymentMethodsAppService;
        private readonly ICurrentUser _currentUser;

        public ExtractiveBillFlowController(IPaymentsAppService paymentAppService, IActorPaymentMethodsAppService actorPaymentMethodsAppService,ICurrentUser currentUser)
        {
            _paymentAppService = paymentAppService;
            _actorPaymentMethodsAppService = actorPaymentMethodsAppService;
            _currentUser = currentUser;
        }


        /// <summary>
        /// Codes whose whole point is to be DISTINGUISHABLE, and which must therefore reach the framework's
        /// error envelope intact. The catch-all below rewrites everything else into
        /// <c>400 { error: &lt;localized sentence&gt; }</c> — a shape with no code in it at all, so a client
        /// cannot tell one failure from another and cannot branch on any of them.
        ///
        /// <para>
        /// The status each one answers with is decided by <see cref="PaymentErrorHttpStatusCodes"/>, not
        /// here: the two multi-merchant codes (E6/S6.1, S6.2) are authorization verdicts and take ABP's
        /// default 403; the conditional-auth denial is mapped to 401; the inconsistent-triple code is
        /// mapped to 400, which is the status this endpoint already answered for it.
        /// </para>
        ///
        /// <para>
        /// <b>E1/S1.5.</b> <c>PAYMENT_ACTOR_HIERARCHY_INCONSISTENT</c> is on this list so that all three
        /// payment flows answer an inconsistent (operator, PDV, terminal) triple identically. DECLARATIVE
        /// has always let it propagate with its code; the two EXTRACTIVE entry points flattened it, which
        /// is why the same misconfiguration was diagnosable on one flow and invisible on the other two.
        /// The status does not move — it was 400 before this list and it is 400 after it — only the code
        /// now survives.
        /// </para>
        ///
        /// <para>
        /// <b>ADR-002.</b> <c>PAYMENT_UNSUPPORTED_PAYMENT_METHOD</c> is on this list so that a TPE sending a
        /// method the platform cannot put on the Fatourati wire (QR on impayés, or a code outside 1-4) gets
        /// the same envelope on every payment flow. DECLARATIVE and the extractive CREATE propagate it with
        /// ABP's envelope already; without this line impayés alone would flatten it.
        /// </para>
        /// </summary>
        /// <summary>
        /// Codes that must propagate instead of being flattened to <c>400 { error }</c> by the
        /// catch-all below.
        ///
        /// <para>
        /// THE INVARIANT, pinned by <c>ExtractiveErrorContractTests</c>: every code that
        /// <see cref="PaymentErrorHttpStatusCodes"/> deliberately maps to something other than 400
        /// belongs here. Choosing a status and then letting the catch-all overwrite it makes the map
        /// a lie on this controller's endpoints, and the lie is not cosmetic - a terminal reads 400
        /// as "my request was wrong, do not retry".
        /// </para>
        /// <para>
        /// That is exactly what the last three were doing. A Fatourati timeout (504), a directory
        /// outage (503) and a directory rejection (500) each arrived at the terminal as 400, so a
        /// transient upstream failure was indistinguishable from a malformed request and the device
        /// never retried. The entitlement refusal (403) was the fourth, and shipped that way.
        /// </para>
        /// <para>
        /// Codes mapped to 400 are deliberately NOT listed: for them the flattened envelope and the
        /// mapped status already agree, and adding them would change the response shape without
        /// changing the status.
        /// </para>
        /// </summary>
        private static bool MustReachTheClientWithItsCode(string? code)
            => code == PaymentErrorCodes.PAYMENT_AUTH_REQUIREMENT_NOT_SATISFIED
               || code == PaymentErrorCodes.PAYMENT_TERMINAL_NOT_HOSTED_BY_CALLER
               || code == PaymentErrorCodes.PAYMENT_TERMINAL_IS_HOST
               || code == PaymentErrorCodes.PAYMENT_ACTOR_HIERARCHY_INCONSISTENT
               || code == PaymentErrorCodes.PAYMENT_OPERATOR_CODE_MISMATCH
               || code == PaymentErrorCodes.PAYMENT_UNSUPPORTED_PAYMENT_METHOD
               // --- carry a deliberate non-400 status; see the invariant above ---
               || code == PaymentErrorCodes.PAYMENT_BILL_NOT_ENTITLED
               || code == PaymentErrorCodes.PAYMENT_NO_FATOURATI_RESPONSE
               || code == PaymentErrorCodes.PAYMENT_DIRECTORY_UNAVAILABLE
               || code == PaymentErrorCodes.PAYMENT_DIRECTORY_REQUEST_REJECTED
               // The two refinements of the auth refusal. Without these the extractive routes would
               // flatten them to 400 and the device would read "malformed request" instead of the
               // recovery instruction - the exact failure the refinement exists to prevent.
               || code == PaymentErrorCodes.PAYMENT_USER_AUTH_REQUIRED
               || code == PaymentErrorCodes.PAYMENT_TERMINAL_SESSION_EXPIRED
               // A missing payment: 404, not the catch-all's 400 and not ABP's default 403.
               || code == PaymentErrorCodes.PAYMENT_NOT_FOUND;


        /// <summary>
        /// The body this endpoint answers with when the catch-all flattens a failure.
        ///
        /// <para>
        /// <b>Additive on purpose.</b> <c>error</c> is the field this endpoint has always returned and
        /// every deployed client reads; it keeps exactly its old value. The rest are new, and they exist
        /// because the flattening used to discard everything except that one sentence: a
        /// <see cref="BusinessException"/> arrives carrying a <c>Code</c> and, for an upstream failure,
        /// Fatourati's own <c>codeRetour</c>, <c>msg</c> and <c>refTxFatourati</c> in its data — and all
        /// of it was thrown away, leaving an app to parse prose that changes with the node's language.
        /// </para>
        ///
        /// <para>
        /// <b>Why the upstream fields matter more than the status.</b> Fatourati's <c>902</c> is a
        /// catch-all: the live data carries at least seven different meanings under it — "DEMANDE
        /// REFUSEE PAR LE CREANCIER" (a business refusal, 95 of 119 rows), "DEMANDE INVALIDE" and
        /// "Le statut est invalide" (our defects), "Merci de renseigner la bonne valeur de votre canal
        /// id" (a configuration error), and "Could not open JPA EntityManager for transaction" (their
        /// database is down). No single HTTP status can describe that set, so the code and the message
        /// are what a client has to branch on. <c>upstreamRef</c> is included because it is the only
        /// handle CMI can trace a call by, and it was previously not captured anywhere on this path.
        /// </para>
        /// </summary>
        private static object FlattenedError(Exception ex)
        {
            // A SOAP timeout is thrown as a bare TimeoutException, on purpose: PaymentProcessingService
            // and PaymentRetryService both `catch (TimeoutException)` to drive retry and async
            // escalation, so making it a BusinessException would silently break that machinery. It
            // therefore has no Code of its own — but the caller still needs to tell "the aggregator did
            // not answer in time" from every other 400, so the code is supplied here, where nothing
            // catches on it. FATOURATI_CONNECTION_TIMEOUT already existed and was unused.
            var code = ex is TimeoutException
                ? PaymentErrorCodes.FATOURATI_CONNECTION_TIMEOUT
                : (ex as BusinessException)?.Code;

            return new
            {
                error = ex.Message,
                code,
                upstreamCode = ex.Data["CodeRetourFatourati"] as string,
                upstreamMessage = ex.Data["MsgFatourati"] as string,
                upstreamRef = ex.Data["RefTxFatourati"] as string
            };
        }

        [HttpPost("impayes")]
        [ConditionalPaymentAuth(PaymentPermissions.Payments.Default)]
        public async Task<ActionResult<GetImpayesResponse>> GetImpayesAsync([FromBody] GetFatouratiImpayesRequest request)
        {
            try
            {
                var forms = await _paymentAppService.GetFatouratiImpaysAsync(request);
                return Ok(forms);
            }
            catch (BusinessException ex) when (MustReachTheClientWithItsCode(ex.Code))
            {
                // Let it propagate so the client gets ABP's error envelope with the CODE, instead of the
                // catch-all below flattening it to 400 { error: <message> }.
                throw;
            }
            catch (Exception ex)
            {
                return BadRequest(FlattenedError(ex));
            }
        }

        // 'payment-methods' endpoint is UNUSED — disabled 2026-07-22 per request.
        // It resolved the actor solely from the terminal_id claim (no SoftPOS support), so it does not
        // fit the conditional-auth model. Re-enable + rework actor resolution only if a client needs it.
        /*
        /// <summary>
        /// Get enabled payment methods by Terminal (Actor) ID.
        /// </summary>
        [HttpGet("payment-methods")]
        [ConditionalPaymentAuth(PaymentPermissions.PaymentMethods.Default)]
        public async Task<ActionResult<List<PaymentMethodDto>>> GetPaymentMethodsAsync()
        {
            try
            {
                var terminalIdClaim = _currentUser.FindClaim("terminal_id")?.Value;
                if (string.IsNullOrWhiteSpace(terminalIdClaim) || !Guid.TryParse(terminalIdClaim, out var terminalId))
                {
                    return Unauthorized(new { error = "Terminal ID claim is missing or invalid." });
                }
                var methods = await _actorPaymentMethodsAppService.GetEnabledMethodsByActorIdAsync(terminalId);
                return Ok(methods);
            }
            catch (BusinessException ex) when (ex.Code == PaymentErrorCodes.PAYMENT_AUTH_REQUIREMENT_NOT_SATISFIED)
            {
                // Auth denial: let it propagate to the unified HTTP 401 mapping instead of masking it as 400.
                throw;
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }
        */
        [HttpPost("create")]
        [ConditionalPaymentAuth(PaymentPermissions.Payments.Create)]
        public async Task<ActionResult<PaymentCreateDto>> CreatePaymentAsync([FromBody] CreatePaymentRequest request)
        {
            try
            {
                var payment = await _paymentAppService.CreatePaymentAsync(request);
                return Ok(payment);
            }
            catch (BusinessException ex) when (MustReachTheClientWithItsCode(ex.Code))
            {
                // Let it propagate so the client gets ABP's error envelope with the CODE, instead of the
                // catch-all below flattening it to 400 { error: <message> }.
                throw;
            }
            catch (Exception ex)
            {
                return BadRequest(FlattenedError(ex));
            }
        }
    }
}
