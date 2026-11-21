// A caller that declares somebody else's operator code should be told.
//
// THE GAP. The merchant a payment is made as has always been DERIVED from the named terminal's PDV -
// ResolveOwningOperatorAsync ignores the body's OperatorCode for that decision, and always has. What
// did NOT exist was any refusal: the comparison only ever produced a log line, under every
// configuration, because Payment read no switch at all.
//
// That left a code that looked enforced and was not. PAYMENT_OPERATOR_CODE_MISMATCH was declared, was
// whitelisted by the extractive controller so it would reach the client, and its own XML doc said it
// was "raised only when MultiMerchant:RejectDeprecatedOperatorCodeMismatch is true" - while being
// thrown by nothing, anywhere in the service. The enforcement lived only in MerchantConfiguration.
//
// So a TPE could declare a foreign operator code on the payment path forever and never learn it was
// wrong. The money always went to the right merchant; the client was never corrected.
//
// WHY THE SWITCH SHIPS OFF. Measured on the dev database, refusing the mismatch today would reject
// 80% of EXTRACTIVE payments, 72% of DECLARATIVE and 11% of TPE_PUSH. The mechanism is what was
// missing; turning it on is a data decision, taken once those logs are clean.
using System;
using System.Reflection;
using System.Threading.Tasks;
using CMIBills.Payment.Payments;
using CMIBills.Payment.Services.Dtos.Grpc.Operator;
using CMIBills.Payment.Services.Dtos.Grpc.Pdv;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Volo.Abp;
using Xunit;

namespace CMIBills.Payment.Tests.Services.Payments
{
    public class OperatorCodeMismatchTests : TerminalKeyedReadCharacterizationBase
    {
        private const string DerivedCode = "789";
        private const string ForeignCode = "987";

        /// <summary>
        /// Invokes the real private guard. Reflecting is the better trade here: this is an internal
        /// rule on the derivation path, not API, and widening it just to test it would be worse.
        /// </summary>
        private void Enforce(string? declaredOperatorCode)
        {
            var method = typeof(PaymentsAppService).GetMethod(
                "EnforceDeprecatedOperatorCodeMismatch", BindingFlags.NonPublic | BindingFlags.Instance);

            method.ShouldNotBeNull(
                "EnforceDeprecatedOperatorCodeMismatch was renamed or removed - if the comparison went " +
                "back to warn-only, the code is advertised as enforced and is not again");

            try
            {
                method!.Invoke(CreateSut(), new object?[]
                {
                    declaredOperatorCode,
                    new OperatorCompleteInfo { ActorCode = DerivedCode, ActorId = Guid.NewGuid() },
                    new PdvCompleteInfo { ActorCode = "1800000003", ActorId = Guid.NewGuid() },
                    "18000003",
                    "DECLARATIVE"
                });
            }
            catch (TargetInvocationException ex) when (ex.InnerException != null)
            {
                throw ex.InnerException;
            }
        }

        /// <summary>Whether this node refuses, read exactly as the guard reads it.</summary>
        private bool NodeRefuses()
        {
            var raw = ServiceProvider
                .GetRequiredService<Microsoft.Extensions.Configuration.IConfiguration>()
                .GetSection(PaymentsAppService.RejectOperatorCodeMismatchConfigKey).Value;

            return bool.TryParse(raw, out var reject) && reject;
        }

        /// <summary>
        /// THE INVARIANT: a mismatch is refused IF AND ONLY IF the node is configured to refuse, and
        /// the derived merchant is used either way.
        ///
        /// <para>
        /// Deliberately not asserting a particular default - that is a data decision per environment,
        /// and a test that encodes it goes red the moment the decision changes rather than when the
        /// behaviour does. The entitlement switch already taught that lesson in this repo.
        /// </para>
        /// </summary>
        [Fact]
        public void AForeignOperatorCode_IsRefusedExactlyWhenTheNodeIsConfiguredToRefuse()
        {
            if (NodeRefuses())
            {
                var ex = Should.Throw<BusinessException>(() => Enforce(ForeignCode));

                ex.Code.ShouldBe(PaymentErrorCodes.PAYMENT_OPERATOR_CODE_MISMATCH);
                ex.Data["DeclaredOperatorCode"].ShouldBe(ForeignCode);
                ex.Data["DerivedOperatorCode"].ShouldBe(DerivedCode);
            }
            else
            {
                Should.NotThrow(() => Enforce(ForeignCode),
                    "with the switch off the disagreement is logged and the derived merchant is used");
            }
        }

        /// <summary>
        /// The matching case must never be refused under any configuration - otherwise turning the
        /// switch on would break every correct caller too, and nobody would ever turn it on.
        /// </summary>
        [Fact]
        public void AnOperatorCodeThatAgrees_IsNeverRefused()
        {
            Should.NotThrow(() => Enforce(DerivedCode));
        }

        /// <summary>
        /// The field is DEPRECATED. Omitting it is the direction callers are being moved in, so it
        /// must stay accepted whatever the switch says - refusing an absent value would punish exactly
        /// the clients that did the right thing.
        /// </summary>
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void AnAbsentOperatorCode_IsNeverRefused(string? declared)
        {
            Should.NotThrow(() => Enforce(declared));
        }

        /// <summary>
        /// The switch must be PRESENT in appsettings. A missing key reads as false and the whole
        /// mechanism silently reverts to the warn-only behaviour this change exists to end - with no
        /// test noticing, which is precisely how it stayed unenforced for so long.
        /// </summary>
        [Fact]
        public void TheSwitch_IsShippedInAppsettingsSoAnOperatorCanFindIt()
        {
            ServiceProvider
                .GetRequiredService<Microsoft.Extensions.Configuration.IConfiguration>()
                .GetSection(PaymentsAppService.RejectOperatorCodeMismatchConfigKey).Value
                .ShouldNotBeNullOrWhiteSpace(
                    PaymentsAppService.RejectOperatorCodeMismatchConfigKey +
                    " must stay present in appsettings.json - an absent switch is an invisible switch");
        }
    }
}
