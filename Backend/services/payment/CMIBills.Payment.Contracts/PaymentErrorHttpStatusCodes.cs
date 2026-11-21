using System.Collections.Generic;
using System.Net;

namespace CMIBills.Payment;

/// <summary>
/// The HTTP status every CMI-facing business error code answers with, in one place.
///
/// <para>
/// <b>Why this is a table and not a series of <c>options.Map(...)</c> calls in the module.</b> ABP
/// answers <c>403 Forbidden</c> for any <c>IBusinessException</c> that has no explicit mapping
/// (<c>DefaultHttpExceptionStatusCodeFinder</c>, Volo.Abp.AspNetCore 9.2.0), so the status a client sees
/// is decided by whether a code appears here — a real part of the API contract, and one that used to be
/// observable only by deploying the service. As a table it is asserted directly:
/// <c>CMIBillsPaymentModule</c> feeds it into <c>AbpExceptionHttpStatusCodeOptions</c> and the test suite
/// reads the same dictionary.
/// </para>
///
/// <para>
/// A code that is deliberately left out answers 403. That is right for an authorization verdict —
/// <c>PAYMENT_TERMINAL_IS_HOST</c> and <c>PAYMENT_TERMINAL_NOT_HOSTED_BY_CALLER</c> are exactly that —
/// and wrong for anything the caller could fix by sending a different request, which is what the
/// <c>BadRequest</c> entries below are.
/// </para>
/// </summary>
public static class PaymentErrorHttpStatusCodes
{
    /// <summary>Error code → HTTP status. Codes absent from this map answer ABP's default 403.</summary>
    public static readonly IReadOnlyDictionary<string, HttpStatusCode> Map =
        new Dictionary<string, HttpStatusCode>
        {
            // Reconciliation
            [Entities.Reconciliations.ReconciliationDomainErrorCodes.BatchNotFound] = HttpStatusCode.NotFound,
            [Entities.Reconciliations.ReconciliationDomainErrorCodes.ItemsRequired] = HttpStatusCode.BadRequest,
            [Entities.Reconciliations.ReconciliationDomainErrorCodes.ItemsLimitExceeded] = HttpStatusCode.BadRequest,

            // Refund notify
            [Entities.Refunds.RefundDomainErrorCodes.TransactionNotFound] = HttpStatusCode.NotFound,
            [Entities.Refunds.RefundDomainErrorCodes.AmountIncorrect] = HttpStatusCode.BadRequest,
            [Entities.Refunds.RefundDomainErrorCodes.StatutTxInvalid] = HttpStatusCode.BadRequest,
            [Entities.Refunds.RefundDomainErrorCodes.TransactionAlreadyRefunded] = HttpStatusCode.Conflict,

            // Conditional-auth denial → unified 401 (not the misleading 400 / auth-state-dependent 403).
            // Fatourati did not answer before our timeout. 504 is the one status that says exactly
            // that, and it becomes reachable now the synchronous timeout is DB-driven (C4) rather than
            // pinned at 100 s, where the upstream always answered first.
            //
            // PAYMENT_FATOURATI_ERROR is deliberately NOT mapped and keeps answering 400. Fatourati's
            // codeRetour 902 is a catch-all: across the live data it carries a biller refusal (95 of
            // 119 rows), three separate defects of our own, a wrong canalID, and "their database is
            // down". No single status describes that set, so a client branches on the upstreamCode and
            // upstreamMessage fields the controller now returns, not on the status.
            [PaymentErrorCodes.PAYMENT_NO_FATOURATI_RESPONSE] = HttpStatusCode.GatewayTimeout,
            // A missing payment is a 404, not ABP's default 403 for IBusinessException. Reported as
            // "forbidden" it is wrong twice over: it tells a terminal its own payment is off-limits,
            // and it makes "this reference does not exist" indistinguishable from a real authorization
            // refusal - the two things a field engineer most needs to tell apart. Observed on .132: a
            // device that called back before the initiating transaction committed got
            // `403 PAYMENT_NOT_FOUND` for a payment that did exist and was its own.
            //
            // Not an existence oracle: the by-reference reads answer out-of-scope as not-found on
            // purpose (F-17), so 404 is the honest status for both "absent" and "not yours" and
            // discloses no more than the code already did. Same decision as D16 took for
            // MerchantConfiguration's TerminalNotFound.
            [PaymentErrorCodes.PAYMENT_NOT_FOUND] = HttpStatusCode.NotFound,

            [PaymentErrorCodes.PAYMENT_AUTH_REQUIREMENT_NOT_SATISFIED] = HttpStatusCode.Unauthorized,
            // The two refinements answer the same 401 - only the code differs, so a client that does
            // not know them still sees exactly the status it saw before.
            [PaymentErrorCodes.PAYMENT_USER_AUTH_REQUIRED] = HttpStatusCode.Unauthorized,
            [PaymentErrorCodes.PAYMENT_TERMINAL_SESSION_EXPIRED] = HttpStatusCode.Unauthorized,

            // E1/S1.5 — an inconsistent (operator, PDV, terminal) triple is a malformed REQUEST, not an
            // authorization verdict: the caller named three actors that are not one chain and can fix it
            // by naming the right ones. Mapping it also makes the three payment flows answer the same
            // thing: DECLARATIVE lets the exception propagate and would otherwise report 403, while
            // EXTRACTIVE has always answered 400 for this case. Same status, same code, all three flows.
            [PaymentErrorCodes.PAYMENT_ACTOR_HIERARCHY_INCONSISTENT] = HttpStatusCode.BadRequest,

            // E1/S1.4 — the deprecated OperatorCode field disagreeing with the derived operator, on a node
            // configured to refuse. Also a malformed request: the fix is to stop sending the field.
            [PaymentErrorCodes.PAYMENT_OPERATOR_CODE_MISMATCH] = HttpStatusCode.BadRequest,

            // 403, not 400: the request is well formed and the bill exists — the caller is simply not
            // entitled to it. A 400 would send an integrator looking for a malformed field, and there
            // is not one. Sibling of PAYMENT_OPERATOR_CODE_MISMATCH in shape but not in status: that
            // one IS a disagreement between two values in the request.
            [PaymentErrorCodes.PAYMENT_BILL_NOT_ENTITLED] = HttpStatusCode.Forbidden,

            // D11 — the three last-bill provisioning refusals. None of them is an authorization verdict,
            // so ABP's default 403 is the wrong answer for all three: a terminal that is refused here has
            // been let through every auth gate and is being turned away because the row the DIRECTORY
            // holds for it cannot be used. 400 is the status the TPE-facing surface already answers for
            // every other refusal on these flows (the ExtractiveBillFlowController catch-all), and it is
            // the one a device will not retry in a loop the way it would a 5xx.
            [PaymentErrorCodes.PAYMENT_INVALID_PDV_ID] = HttpStatusCode.BadRequest,
            [PaymentErrorCodes.PAYMENT_TERMINAL_PDV_NOT_FOUND] = HttpStatusCode.BadRequest,
            [PaymentErrorCodes.PAYMENT_INVALID_EXTERNAL_TERMINAL_ID_FORMAT] = HttpStatusCode.BadRequest,

            // ADR-002 — a payment-method code the boundary cannot translate (unknown, or QR on a Fatourati
            // SOAP path). A malformed request, not a verdict: the caller sends one of 1/3/4 and it works.
            // Before this code existed the same input went to Fatourati as an empty modeID and came back as
            // a MAC refusal (PAYMENT_FATOURATI_ERROR, 400) — same status, but nothing pointed at the cause.
            [PaymentErrorCodes.PAYMENT_UNSUPPORTED_PAYMENT_METHOD] = HttpStatusCode.BadRequest,

            // Error-contract audit (2026-09-09) — the three codes GrpcErrorTranslator raises when the
            // configuration service refuses. Each answered ABP's default 403 before, which was wrong
            // in three different ways, so each gets the status that actually describes it.
            //
            // A PDV whose ParentActorId names no operator is a mis-provisioned row. The caller cannot
            // retry its way out of it and nobody is forbidden anything: 400, the same status the other
            // D11 provisioning refusals answer.
            [PaymentErrorCodes.PAYMENT_PDV_OWNER_NOT_RESOLVED] = HttpStatusCode.BadRequest,

            // The configuration service is down or failed. Nothing the caller sent is wrong and the
            // request IS worth retrying — the one thing a 4xx would tell them not to do. 503 also
            // distinguishes it from PAYMENT_NO_FATOURATI_RESPONSE (504), which is an upstream that
            // accepted the call and did not answer in time.
            [PaymentErrorCodes.PAYMENT_DIRECTORY_UNAVAILABLE] = HttpStatusCode.ServiceUnavailable,

            // We sent the configuration service something malformed. That is our defect, not the
            // caller's, so it must not be reported as a bad request from them: 500, honestly.
            [PaymentErrorCodes.PAYMENT_DIRECTORY_REQUEST_REJECTED] = HttpStatusCode.InternalServerError,
        };
}
