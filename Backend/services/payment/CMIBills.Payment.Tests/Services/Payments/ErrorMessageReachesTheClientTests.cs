// The message written for an error code must be the message the client is shown.
//
// F-19 set SendExceptionsDetailsToClients = false, which is right - no internal exception text should
// reach a terminal. ABP's escape hatch is LOCALIZATION, and Payment could not use it: ABP matches the
// code segment before the first colon against a registered namespace, then looks the WHOLE code up as
// the key. Payment registers "Payments" and names its codes PAYMENT_SCREAMING_SNAKE with no colon at
// all, so nothing ever matched.
//
// Measured on the live .132 stack, not inferred - an entitlement refusal returned:
//   { "code": "PAYMENT_BILL_NOT_ENTITLED", "message": "An internal error occurred during your request!" }
// while 57 of the 58 codes already had a written, translated en/fr/ar entry nobody had ever seen.
//
// Renaming 58 codes to satisfy the framework was rejected: the code is a WIRE CONTRACT - terminals and
// the back office match on it, and it keys PaymentErrorHttpStatusCodes. PaymentErrorMessageLocalizer
// decorates the converter instead.
//
// THE DECORATOR IS BUILT DIRECTLY HERE, not resolved from the container. This test project's host is
// deliberately minimal - CreateSut() assembles services by hand and AbpLocalizationOptions carries
// only framework resources - so resolving it would test the harness, not the decision. What the
// decorator does with a given answer is pinned here; that it is WIRED is proven against the running
// stack by etc/docker/post-deploy-smoke-132.py.
using System;
using CMIBills.Payment.ExceptionHandling;
using CMIBills.Payment.Localization;
using Microsoft.Extensions.Localization;
using NSubstitute;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Http;
using Xunit;
using IExceptionToErrorInfoConverter = Volo.Abp.AspNetCore.ExceptionHandling.IExceptionToErrorInfoConverter;

namespace CMIBills.Payment.Tests.Services.Payments
{
    public class ErrorMessageReachesTheClientTests
    {
        private const string Generic = "An internal error occurred during your request!";
        private const string RawLeak = "RAW-INTERNAL-TEXT-THAT-MUST-NOT-LEAK";

        private readonly IExceptionToErrorInfoConverter _inner = Substitute.For<IExceptionToErrorInfoConverter>();
        private readonly IStringLocalizer<PaymentResource> _localizer = Substitute.For<IStringLocalizer<PaymentResource>>();

        public ErrorMessageReachesTheClientTests()
        {
            // Default: nothing is written for any key. Individual tests opt a key in.
            _localizer[Arg.Any<string>()].Returns(ci =>
                new LocalizedString(ci.Arg<string>(), ci.Arg<string>(), resourceNotFound: true));
        }

        private void GivenAWrittenMessage(string code, string message) =>
            _localizer[code].Returns(new LocalizedString(code, message, resourceNotFound: false));

        /// <summary>Whatever ABP decided, before the decorator sees it.</summary>
        private void GivenAbpProduced(string message) =>
            _inner.Convert(Arg.Any<Exception>(), Arg.Any<Action<Volo.Abp.AspNetCore.ExceptionHandling.AbpExceptionHandlingOptions>>())
                  .Returns(new RemoteServiceErrorInfo(message));

        private string MessageSeenByTheClient(Exception exception) =>
            new PaymentErrorMessageLocalizer(_inner, _localizer)
                .Convert(exception, _ => { })
                .Message;

        /// <summary>
        /// The refusal that exposed the defect. It shows the sentence written for it, and the raw
        /// exception text is still never what is shown - F-19 is not weakened.
        /// </summary>
        [Fact]
        public void ACodeWithAWrittenMessage_ShowsIt()
        {
            GivenAbpProduced(Generic);
            GivenAWrittenMessage(PaymentErrorCodes.PAYMENT_BILL_NOT_ENTITLED,
                "This bill is not in the catalogue this terminal is allowed to collect.");

            var message = MessageSeenByTheClient(new BusinessException(
                code: PaymentErrorCodes.PAYMENT_BILL_NOT_ENTITLED, message: RawLeak));

            message.ShouldBe("This bill is not in the catalogue this terminal is allowed to collect.");
            message.Contains(RawLeak).ShouldBeFalse(
                "the written entry is shown, never the raw exception text");
        }

        /// <summary>
        /// Must not invent messages. An unknown code has nothing written for it, so the generic
        /// string is the correct answer - leaking the raw text is exactly what F-19 forbids.
        /// </summary>
        [Fact]
        public void ACodeWithNothingWrittenForIt_StillGetsTheGenericMessage()
        {
            GivenAbpProduced(Generic);

            var message = MessageSeenByTheClient(new BusinessException(
                code: "PAYMENT_THIS_CODE_HAS_NO_ENTRY_ANYWHERE", message: RawLeak));

            message.ShouldBe(Generic);
            message.Contains(RawLeak).ShouldBeFalse();
        }

        /// <summary>
        /// When ABP already produced a real message - details on, a UserFriendlyException, or a code
        /// it could localize itself - that message wins and the decorator does not second-guess it.
        /// </summary>
        [Fact]
        public void AMessageAbpAlreadyResolved_IsLeftExactlyAsItWas()
        {
            GivenAbpProduced("Le montant saisi dépasse votre plafond.");
            GivenAWrittenMessage(PaymentErrorCodes.PAYMENT_BILL_NOT_ENTITLED, "SHOULD NOT WIN");

            MessageSeenByTheClient(new BusinessException(
                    code: PaymentErrorCodes.PAYMENT_BILL_NOT_ENTITLED, message: RawLeak))
                .ShouldBe("Le montant saisi dépasse votre plafond.");
        }

        /// <summary>Nothing to look up, so nothing to change.</summary>
        [Fact]
        public void AnExceptionWithNoCode_IsUntouched()
        {
            GivenAbpProduced(Generic);

            MessageSeenByTheClient(new InvalidOperationException("boom")).ShouldBe(Generic);
        }
    }
}
