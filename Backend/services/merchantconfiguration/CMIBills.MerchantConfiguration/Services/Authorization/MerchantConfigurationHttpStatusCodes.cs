using CMIBills.Shared.Payments;
using Volo.Abp.AspNetCore.ExceptionHandling;

namespace CMIBills.MerchantConfiguration.Services.Authorization
{
    /// <summary>
    /// The service's error-code → HTTP-status map, extracted from
    /// <c>CMIBillsMerchantConfigurationModule.ConfigureServices</c> so the statuses a TPE keys on can be
    /// asserted directly. The module calls <see cref="Apply"/>; nothing else configures
    /// <see cref="AbpExceptionHttpStatusCodeOptions"/> for this service.
    /// </summary>
    public static class MerchantConfigurationHttpStatusCodes
    {
        public static void Apply(AbpExceptionHttpStatusCodeOptions options)
        {
            // Conditional (PDV × mode) auth denial → unified HTTP 401 (mirrors the Payment service's
            // PAYMENT_AUTH_REQUIREMENT_NOT_SATISFIED). Same status whether or not a user is present,
            // so the endpoint is not an auth-state oracle.
            options.Map(
                MerchantConfigurationDomainErrorCodes.AuthRequirementNotSatisfied,
                System.Net.HttpStatusCode.Unauthorized);

            // The two refinements of that denial answer the SAME 401 - only the code differs, so the
            // endpoint is no more of an auth-state oracle than it was, and a client that does not know
            // them sees exactly the status it saw before. What changes is that a device can finally
            // tell "log the operator in" from "your own session died", which it could not before and
            // which is why it always guessed the first.
            options.Map(
                MerchantConfigurationDomainErrorCodes.UserAuthRequired,
                System.Net.HttpStatusCode.Unauthorized);

            options.Map(
                MerchantConfigurationDomainErrorCodes.TerminalSessionExpired,
                System.Net.HttpStatusCode.Unauthorized);

            // MULTI-MERCHANT (E8/S8.3). "You named the box, not a merchant" is a request the caller can
            // fix by naming one, so it is a 400 and not a 403 — a permission is not what is missing.
            // Pinned here because without a mapping the same refusal surfaced as ABP's default 403 on
            // the declarative route and as the extractive controller's F-54 400 envelope: one logical
            // condition, two statuses, and a TPE keying on the status behaving differently for each.
            options.Map(
                MerchantConfigurationDomainErrorCodes.TerminalIsHost,
                System.Net.HttpStatusCode.BadRequest);

            // D16. An unknown terminal is a 404, not ABP's default 403 for IBusinessException. A
            // "not found" reported as "forbidden" is wrong twice over: it tells a terminal that its own
            // id is off-limits, and it makes a missing view row indistinguishable from a scope denial —
            // the two conditions a field engineer most needs to tell apart. Not an existence oracle:
            // [RequireActorAccess] (TerminalCallerRule.SelfOnly) has already refused every id but the
            // caller's own before the app service is entered.
            options.Map(
                MerchantConfigurationDomainErrorCodes.TerminalNotFound,
                System.Net.HttpStatusCode.NotFound);

            // ADR-002. A payment-method code the Fatourati boundary cannot translate (outside 1-4, or the QR
            // method, which never goes to Fatourati) is a malformed REQUEST: 400, with the same code the
            // Payment service answers, so a TPE branches on one code for both catalogue and payment.
            options.Map(
                UnsupportedPaymentMethodException.ErrorCode,
                System.Net.HttpStatusCode.BadRequest);

            // S1.2/S1.4 (ADR-006), the catalogue half. Neither is an authorization verdict — one says the
            // terminal's own row cannot name a merchant, the other says the caller sent an operator code that
            // disagrees with it — so both are 400 rather than ABP's default 403, matching the statuses Payment
            // already answers for PAYMENT_OPERATOR_CODE_MISMATCH and its provisioning refusals.
            options.Map(
                MerchantConfigurationDomainErrorCodes.PdvOwnerNotResolved,
                System.Net.HttpStatusCode.BadRequest);

            options.Map(
                MerchantConfigurationDomainErrorCodes.OperatorCodeMismatch,
                System.Net.HttpStatusCode.BadRequest);

            // D16 again, one route over: /declarative/forms/bills/{billId}. A bill with no active form
            // answered 403, the same status its actor gate answers, so "this bill has no form" and "you
            // may not read this bill" were one answer to the TPE. The gRPC sibling already reports this
            // condition as NotFound with this code; the REST path now agrees.
            options.Map(
                MerchantConfigurationDomainErrorCodes.FormNotFound,
                System.Net.HttpStatusCode.NotFound);
        }
    }
}
