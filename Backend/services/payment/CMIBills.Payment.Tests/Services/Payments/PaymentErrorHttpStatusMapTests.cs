// ---------------------------------------------------------------------------------------------
// The HTTP status contract, asserted rather than deployed.
//
// PaymentErrorHttpStatusCodes.Map is the whole reason that table exists as data instead of as a run
// of options.Map(...) calls inside CMIBillsPaymentModule: the status a CMI-facing error answers with
// is part of the API contract, and it used to be observable only by standing the service up. The
// module feeds this dictionary into AbpExceptionHttpStatusCodeOptions verbatim, so what is asserted
// here is what a client gets.
//
// A code that is ABSENT answers ABP's default 403 (DefaultHttpExceptionStatusCodeFinder,
// Volo.Abp.AspNetCore 9.2.0) — which is why absence is asserted as deliberately as presence.
// ---------------------------------------------------------------------------------------------

using System.Net;
using Shouldly;
using Xunit;

namespace CMIBills.Payment.Tests.Services.Payments
{
    public class PaymentErrorHttpStatusMapTests
    {
        [Theory]
        // D11 — the three last-bill provisioning refusals. Not authorization verdicts, so 403 is wrong.
        [InlineData(PaymentErrorCodes.PAYMENT_INVALID_PDV_ID, HttpStatusCode.BadRequest)]
        [InlineData(PaymentErrorCodes.PAYMENT_TERMINAL_PDV_NOT_FOUND, HttpStatusCode.BadRequest)]
        [InlineData(PaymentErrorCodes.PAYMENT_INVALID_EXTERNAL_TERMINAL_ID_FORMAT, HttpStatusCode.BadRequest)]
        // The mappings that were already part of the contract, held here so the table cannot lose one.
        [InlineData(PaymentErrorCodes.PAYMENT_AUTH_REQUIREMENT_NOT_SATISFIED, HttpStatusCode.Unauthorized)]
        [InlineData(PaymentErrorCodes.PAYMENT_ACTOR_HIERARCHY_INCONSISTENT, HttpStatusCode.BadRequest)]
        [InlineData(PaymentErrorCodes.PAYMENT_OPERATOR_CODE_MISMATCH, HttpStatusCode.BadRequest)]
        // C2 — Fatourati did not answer before our timeout. Reachable now the synchronous timeout is
        // DB-driven rather than pinned at 100 s, where the upstream always answered first.
        [InlineData(PaymentErrorCodes.PAYMENT_NO_FATOURATI_RESPONSE, HttpStatusCode.GatewayTimeout)]
        // ADR-002 — a payment-method code the Fatourati boundary cannot translate. A malformed request, 400.
        [InlineData(PaymentErrorCodes.PAYMENT_UNSUPPORTED_PAYMENT_METHOD, HttpStatusCode.BadRequest)]
        // MOVED here from the unmapped list, reversing an earlier decision. That decision read:
        // "out-of-scope reads are answered as not-found and must stay indistinguishable from a
        // reference that does not exist (F-17) — including in their status."
        //
        // The INVARIANT is kept, and it never required 403. Both conditions raise this same code —
        // EnsurePaymentInCallerScopeAsync throws PAYMENT_NOT_FOUND for out-of-scope exactly as the
        // absent-row branch does — so whatever status it maps to, the two stay identical. 403 was
        // simply where they landed by not mapping anything.
        //
        // What 403 cost: a device asking for its OWN payment was told "forbidden". Observed on .132,
        // where a terminal that called back before the initiating transaction committed got
        // `403 PAYMENT_NOT_FOUND` for a payment that existed and was its own. That also made a real
        // authorization refusal indistinguishable from a missing reference — the two conditions a
        // field engineer most needs to tell apart. Same reasoning D16 applied to
        // MerchantConfiguration's TerminalNotFound.
        [InlineData(PaymentErrorCodes.PAYMENT_NOT_FOUND, HttpStatusCode.NotFound)]
        public void MappedCodes_AnswerTheStatusTheContractPromises(string code, HttpStatusCode expected)
        {
            PaymentErrorHttpStatusCodes.Map.ContainsKey(code).ShouldBeTrue(
                $"{code} is absent from the map, so it answers ABP's default 403.");

            PaymentErrorHttpStatusCodes.Map[code].ShouldBe(expected);
        }

        [Theory]
        // Authorization verdicts. 403 is the truthful answer, so these are deliberately NOT mapped.
        [InlineData(PaymentErrorCodes.PAYMENT_TERMINAL_IS_HOST)]
        [InlineData(PaymentErrorCodes.PAYMENT_TERMINAL_NOT_HOSTED_BY_CALLER)]
        // C2, deliberately. Fatourati's codeRetour 902 is a catch-all: the live data carries a biller
        // refusal under it (95 of 119 rows), three defects of our own, a wrong canalID, and "their
        // database is down". No single status describes that set, so this code keeps flattening to 400
        // and a client branches on the upstreamCode / upstreamMessage fields instead. Mapping it to
        // 502 would have mis-reported the large majority of real cases as a broken gateway.
        [InlineData(PaymentErrorCodes.PAYMENT_FATOURATI_ERROR)]
        public void UnmappedCodes_AreLeftToAbpsDefaultForbidden(string code)
        {
            PaymentErrorHttpStatusCodes.Map.ContainsKey(code).ShouldBeFalse();
        }
    }
}
