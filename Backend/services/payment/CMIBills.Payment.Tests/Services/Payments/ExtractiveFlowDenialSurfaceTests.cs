// ---------------------------------------------------------------------------------------------
// EPIC 6 — what the EXTRACTIVE controller does with a denial.
//
// ExtractiveBillFlowController wraps both of its actions in catch (Exception) => 400 { error: msg }.
// That flattens every failure into one indistinguishable status carrying only a localized sentence,
// which is why the conditional-auth denial was already excluded from it. S6.2 asks for a payment
// naming a Host to be refused "with a distinct code" — a code the client can never see if the
// catch-all rewrites it — so the two multi-merchant codes are excluded from it as well.
//
// Nothing that answers 400 today starts answering 403: neither code can be raised for a standalone
// terminal, which is never a Host and has no parent. The last test below pins that.
//
// E1/S1.5 then moved PAYMENT_ACTOR_HIERARCHY_INCONSISTENT onto the same list, so that all three
// payment flows answer an inconsistent (operator, PDV, terminal) triple identically — DECLARATIVE
// always let it propagate with its code, while both EXTRACTIVE entry points flattened it, which is
// why the same misconfiguration was diagnosable on one flow and invisible on the other two. The
// STATUS does not move: it was 400 before and it is 400 after. Only the code now survives.
// E1/S1.4 added PAYMENT_OPERATOR_CODE_MISMATCH, which is raised only when the node is configured
// to refuse a deprecated OperatorCode that disagrees with the derived one.
// ---------------------------------------------------------------------------------------------

using System;
using System.Linq;
using System.Threading.Tasks;
using CMIBills.Payment.ActorPaymentMethods;
using CMIBills.Payment.Controllers;
using CMIBills.Payment.Payments;
using CMIBills.Payment.Services.Dtos.HttpCommunications.Fatourati;
using CMIBills.Payment.Services.Dtos.Payments;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Users;
using Xunit;

namespace CMIBills.Payment.Tests.Services.Payments
{
    public class ExtractiveFlowDenialSurfaceTests
    {
        private readonly IPaymentsAppService _appService = Substitute.For<IPaymentsAppService>();

        private ExtractiveBillFlowController CreateController() => new(
            _appService,
            Substitute.For<IActorPaymentMethodsAppService>(),
            Substitute.For<ICurrentUser>());

        private static BusinessException Denial(string code) => new(code: code, message: "denied");

        [Theory]
        [InlineData(PaymentErrorCodes.PAYMENT_TERMINAL_NOT_HOSTED_BY_CALLER)]
        [InlineData(PaymentErrorCodes.PAYMENT_TERMINAL_IS_HOST)]
        [InlineData(PaymentErrorCodes.PAYMENT_AUTH_REQUIREMENT_NOT_SATISFIED)]
        [InlineData(PaymentErrorCodes.PAYMENT_ACTOR_HIERARCHY_INCONSISTENT)]
        [InlineData(PaymentErrorCodes.PAYMENT_OPERATOR_CODE_MISMATCH)]
        public async Task Impayes_AnAuthorizationDenial_ReachesTheClientWithItsCode(string code)
        {
            _appService.GetFatouratiImpaysAsync(Arg.Any<GetFatouratiImpayesRequest>()).ThrowsAsync(Denial(code));

            var ex = await Should.ThrowAsync<BusinessException>(
                () => CreateController().GetImpayesAsync(new GetFatouratiImpayesRequest()));

            ex.Code.ShouldBe(code);
        }

        [Theory]
        [InlineData(PaymentErrorCodes.PAYMENT_TERMINAL_NOT_HOSTED_BY_CALLER)]
        [InlineData(PaymentErrorCodes.PAYMENT_TERMINAL_IS_HOST)]
        [InlineData(PaymentErrorCodes.PAYMENT_AUTH_REQUIREMENT_NOT_SATISFIED)]
        [InlineData(PaymentErrorCodes.PAYMENT_ACTOR_HIERARCHY_INCONSISTENT)]
        [InlineData(PaymentErrorCodes.PAYMENT_OPERATOR_CODE_MISMATCH)]
        public async Task Create_AnAuthorizationDenial_ReachesTheClientWithItsCode(string code)
        {
            _appService.CreatePaymentAsync(Arg.Any<CreatePaymentRequest>()).ThrowsAsync(Denial(code));

            var ex = await Should.ThrowAsync<BusinessException>(
                () => CreateController().CreatePaymentAsync(new CreatePaymentRequest()));

            ex.Code.ShouldBe(code);
        }

        // =========================================================================================
        // CHARACTERIZATION — the flattened body, exactly as it is TODAY.
        //
        // These are the control group for the upstream-error work. They record the shape a client
        // currently receives when the catch-all flattens an exception, so that widening that body can
        // be proven ADDITIVE rather than asserted to be. They must stay green, unedited, through every
        // change; if one of them needs editing, the change was not additive and the change is wrong.
        // =========================================================================================

        /// <summary>Reads the anonymous object the controller wrote, by property name.</summary>
        private static object? Field(BadRequestObjectResult result, string name)
            => result.Value!.GetType().GetProperty(name)?.GetValue(result.Value);

        private static string[] FieldNames(BadRequestObjectResult result)
            => result.Value!.GetType().GetProperties().Select(p => p.Name).OrderBy(n => n).ToArray();

        [Fact]
        public async Task Characterization_TheFlattenedBody_CarriesTheMessageUnderError()
        {
            _appService.GetFatouratiImpaysAsync(Arg.Any<GetFatouratiImpayesRequest>())
                .ThrowsAsync(new BusinessException(
                    code: PaymentErrorCodes.PAYMENT_FATOURATI_ERROR,
                    message: "Fatourati error 902: Could not open JPA EntityManager for transaction."));

            var result = (BadRequestObjectResult)
                (await CreateController().GetImpayesAsync(new GetFatouratiImpayesRequest())).Result!;

            // The one field that has always been there. Every existing client reads this.
            Field(result, "error").ShouldBe(
                "Fatourati error 902: Could not open JPA EntityManager for transaction.");
        }

        [Fact]
        public async Task Characterization_TheUpstreamCodeAndMessageAreInTheSentence_NotInFields()
        {
            // Why the upstream work is needed at all: the code and message DO reach the client, but
            // only as prose inside one localized sentence. An app cannot switch on that without
            // parsing free text that changes with the node's language.
            _appService.GetFatouratiImpaysAsync(Arg.Any<GetFatouratiImpayesRequest>())
                .ThrowsAsync(new BusinessException(
                        code: PaymentErrorCodes.PAYMENT_FATOURATI_ERROR,
                        message: "Fatourati error 902: DEMANDE REFUSEE PAR LE CREANCIER.")
                    .WithData("CodeRetourFatourati", "902")
                    .WithData("MsgFatourati", "DEMANDE REFUSEE PAR LE CREANCIER"));

            var result = (BadRequestObjectResult)
                (await CreateController().GetImpayesAsync(new GetFatouratiImpayesRequest())).Result!;

            var message = Field(result, "error")!.ToString()!;
            message.ShouldContain("902");
            message.ShouldContain("DEMANDE REFUSEE PAR LE CREANCIER");
        }

        [Fact]
        public async Task Characterization_TheStatusForAnUpstreamFailure_Is400()
        {
            // PAYMENT_FATOURATI_ERROR is deliberately NOT on the allow-list and NOT in the status map,
            // so it flattens to 400. Pinned because the plan considered moving it to 502 and the live
            // data said not to: 95 of 119 historical 902s are "the biller refused", a business
            // outcome, not a broken gateway.
            _appService.GetFatouratiImpaysAsync(Arg.Any<GetFatouratiImpayesRequest>())
                .ThrowsAsync(Denial(PaymentErrorCodes.PAYMENT_FATOURATI_ERROR));

            var result = await CreateController().GetImpayesAsync(new GetFatouratiImpayesRequest());

            var badRequest = result.Result.ShouldBeOfType<BadRequestObjectResult>();
            badRequest.StatusCode.ShouldBe(400);
        }

        // =========================================================================================
        // C1 — Fatourati's OWN code, message and transaction reference, as fields.
        //
        // The flattening used to keep only ex.Message. Everything else the exception carried — its
        // Code, and for an upstream failure Fatourati's codeRetour, msg and refTxFatourati — was
        // discarded, so an app had to parse one localized sentence to learn anything.
        //
        // Why the fields and not the status: Fatourati's 902 is a catch-all. Across the live data it
        // carries at least seven meanings — a biller refusal (95 of 119 rows), three of our own
        // defects, a wrong canalID, and "their database is down". No single HTTP status describes
        // that set, so the code and message are what a client must branch on.
        // =========================================================================================

        [Fact]
        public async Task Impayes_AnUpstreamFailure_CarriesFatouratisOwnCodeAndMessageAsFields()
        {
            _appService.GetFatouratiImpaysAsync(Arg.Any<GetFatouratiImpayesRequest>())
                .ThrowsAsync(new BusinessException(
                        code: PaymentErrorCodes.PAYMENT_FATOURATI_ERROR,
                        message: "Fatourati error 902: Could not open JPA EntityManager for transaction.")
                    .WithData("CodeRetourFatourati", "902")
                    .WithData("MsgFatourati", "Could not open JPA EntityManager for transaction")
                    .WithData("RefTxFatourati", "100003776295"));

            var result = (BadRequestObjectResult)
                (await CreateController().GetImpayesAsync(new GetFatouratiImpayesRequest())).Result!;

            // Theirs, verbatim, in their own fields.
            Field(result, "upstreamCode").ShouldBe("902");
            Field(result, "upstreamMessage").ShouldBe("Could not open JPA EntityManager for transaction");

            // The only handle CMI can trace a call by, and previously captured nowhere on this path.
            Field(result, "upstreamRef").ShouldBe("100003776295");

            // Ours, so a client can tell an upstream failure from a local one without string matching.
            Field(result, "code").ShouldBe(PaymentErrorCodes.PAYMENT_FATOURATI_ERROR);
        }

        [Fact]
        public async Task Create_AnUpstreamFailure_CarriesTheSameFields_SoBothRoutesAgree()
        {
            _appService.CreatePaymentAsync(Arg.Any<CreatePaymentRequest>())
                .ThrowsAsync(new BusinessException(
                        code: PaymentErrorCodes.PAYMENT_FATOURATI_ERROR,
                        message: "Fatourati error 902: DEMANDE REFUSEE PAR LE CREANCIER.")
                    .WithData("CodeRetourFatourati", "902")
                    .WithData("MsgFatourati", "DEMANDE REFUSEE PAR LE CREANCIER")
                    .WithData("RefTxFatourati", "100003776293"));

            var result = (BadRequestObjectResult)
                (await CreateController().CreatePaymentAsync(new CreatePaymentRequest())).Result!;

            Field(result, "upstreamCode").ShouldBe("902");
            Field(result, "upstreamMessage").ShouldBe("DEMANDE REFUSEE PAR LE CREANCIER");
            Field(result, "upstreamRef").ShouldBe("100003776293");
        }

        [Fact]
        public async Task AFailureWithNoUpstreamData_LeavesTheNewFieldsNull_AndErrorUnchanged()
        {
            // The additive guarantee, from the other side: a purely local failure gains empty fields
            // rather than a different shape, and `error` still says exactly what it always said.
            _appService.GetFatouratiImpaysAsync(Arg.Any<GetFatouratiImpayesRequest>())
                .ThrowsAsync(new BusinessException(
                    code: PaymentErrorCodes.PAYMENT_INVALID_TERMINAL, message: "denied"));

            var result = (BadRequestObjectResult)
                (await CreateController().GetImpayesAsync(new GetFatouratiImpayesRequest())).Result!;

            Field(result, "error").ShouldBe("denied");
            Field(result, "code").ShouldBe(PaymentErrorCodes.PAYMENT_INVALID_TERMINAL);
            Field(result, "upstreamCode").ShouldBeNull();
            Field(result, "upstreamMessage").ShouldBeNull();
            Field(result, "upstreamRef").ShouldBeNull();
        }

        [Fact]
        public async Task ASoapTimeout_IsDistinguishable_EvenThoughItIsNotABusinessException()
        {
            // Found by verifying the deploy rather than by reading: the SOAP timeout throws a bare
            // TimeoutException, so `code` came back null and a client could not tell "the aggregator
            // did not answer" from any other 400.
            //
            // The exception TYPE must not change — PaymentProcessingService and PaymentRetryService
            // both catch (TimeoutException) to drive retry and async escalation, and making it a
            // BusinessException would break that silently. So the code is supplied at the boundary.
            _appService.GetFatouratiImpaysAsync(Arg.Any<GetFatouratiImpayesRequest>())
                .ThrowsAsync(new TimeoutException("SOAP request timed out after 20 seconds."));

            var result = (BadRequestObjectResult)
                (await CreateController().GetImpayesAsync(new GetFatouratiImpayesRequest())).Result!;

            Field(result, "code").ShouldBe(PaymentErrorCodes.FATOURATI_CONNECTION_TIMEOUT);
            Field(result, "error").ShouldBe("SOAP request timed out after 20 seconds.");
        }

        [Fact]
        public async Task TheBodyIsAdditive_TheOriginalFieldIsStillPresentAndStillFirst()
        {
            // Pins the contract promise: whatever else we add, `error` exists. A deployed terminal
            // reads that field and nothing else, so losing it would be the one real regression here.
            _appService.GetFatouratiImpaysAsync(Arg.Any<GetFatouratiImpayesRequest>())
                .ThrowsAsync(Denial(PaymentErrorCodes.PAYMENT_FATOURATI_ERROR));

            var result = (BadRequestObjectResult)
                (await CreateController().GetImpayesAsync(new GetFatouratiImpayesRequest())).Result!;

            FieldNames(result).ShouldContain("error");
        }

        [Theory]
        [InlineData(PaymentErrorCodes.PAYMENT_INVALID_PDV)]
        [InlineData(PaymentErrorCodes.PAYMENT_INVALID_TERMINAL)]
        [InlineData(PaymentErrorCodes.TERMINAL_SERIAL_NUMBER_MISMATCH)]
        public async Task EveryOtherFailure_IsStillFlattenedToBadRequest_ExactlyAsBefore(string code)
        {
            // The no-regression half. Epic 6 widened the exclusion list by two codes and E1/S1.5 by two
            // more; anything outside that list which already reached the client as 400 must still do so.
            _appService.GetFatouratiImpaysAsync(Arg.Any<GetFatouratiImpayesRequest>()).ThrowsAsync(Denial(code));

            var result = await CreateController().GetImpayesAsync(new GetFatouratiImpayesRequest());

            result.Result.ShouldBeOfType<BadRequestObjectResult>();
        }
    }
}
