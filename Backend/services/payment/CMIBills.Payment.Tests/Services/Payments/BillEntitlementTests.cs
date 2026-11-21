// Entitlement on the PAYMENT path.
//
// The catalogue read already scopes what a terminal may SEE to its bill group. The payment path then
// accepted a biller code and a bill code as free input and never consulted that group, so entitlement
// was enforced by filtering what you are shown and never re-checked on what you submit. These tests
// pin the check that closes it, and - just as importantly - pin that the DECISION and the
// CONSEQUENCE are separate: the verdict is reached and logged identically everywhere, and only a
// per-node switch decides whether it also refuses. That split is what makes the switch safe to move,
// because on live data a strict refusal rejects about 5% of payments outright and finds no catalogue
// at all for a further 32%.
//
// The decision is reached through the real MerchantConfigService over a substituted gRPC client, so
// what is exercised is the production resolution order, not a re-implementation of it.
using System;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using CMIBills.MerchantConfiguration;
using CMIBills.Payment.Payments;
using Microsoft.Extensions.DependencyInjection;
using Grpc.Core;
using Volo.Abp;
using NSubstitute;
using Shouldly;
using Xunit;

namespace CMIBills.Payment.Tests.Services.Payments
{
    public class BillEntitlementTests : TerminalKeyedReadCharacterizationBase
    {
        private const string Flow = "TPE_PUSH";
        private const string TerminalCode = "18000003";
        private const string BillCode = "01";

        /// <summary>
        /// Teaches the substituted MerchantConfiguration client how to answer the entitlement RPC, and
        /// records what it was asked so the resolution order can be asserted rather than assumed.
        /// </summary>
        private void GivenEntitlement(bool entitled, Action<CheckBillEntitlementRequest>? capture = null)
        {
            MerchantConfigGrpcClient
                .CheckBillEntitlementAsync(
                    Arg.Any<CheckBillEntitlementRequest>(), Arg.Any<Metadata>(),
                    Arg.Any<DateTime?>(), Arg.Any<CancellationToken>())
                .Returns(ci =>
                {
                    capture?.Invoke(ci.Arg<CheckBillEntitlementRequest>());
                    return UnaryCall(new CheckBillEntitlementResponse { Entitled = entitled });
                });
        }

        /// <summary>
        /// The decision is a private method: it is deliberately not public API, and exposing it only
        /// to test it would be a worse trade than reflecting on it here. The enum is compared by name
        /// so this does not bind to its ordinal values.
        /// </summary>
        private static async Task<string> EvaluateAsync(
            PaymentsAppService sut, string terminalGroup, string pdvGroup, string billCode)
        {
            var method = typeof(PaymentsAppService).GetMethod(
                "EvaluateBillEntitlementAsync", BindingFlags.NonPublic | BindingFlags.Instance);

            method.ShouldNotBeNull("EvaluateBillEntitlementAsync was renamed or removed");

            var task = (Task)method!.Invoke(
                sut, new object?[] { terminalGroup, pdvGroup, billCode, Flow, TerminalCode })!;
            await task;

            return task.GetType().GetProperty("Result")!.GetValue(task)!.ToString()!;
        }

        // ------------------------------------------------------------------ the rule

        [Fact]
        public async Task ABillInsideTheTerminalsOwnGroup_IsEntitled()
        {
            CheckBillEntitlementRequest? asked = null;
            GivenEntitlement(true, r => asked = r);

            var verdict = await EvaluateAsync(CreateSut(), "BG00007", "BG00001", BillCode);

            verdict.ShouldBe("Entitled");
            asked.ShouldNotBeNull();
            asked!.GroupCode.ShouldBe("BG00007", "the terminal's own group must win over its PDV's");
            asked.BillCode.ShouldBe(BillCode);
        }

        [Fact]
        public async Task ABillOutsideTheResolvedGroup_IsNotEntitled()
        {
            GivenEntitlement(false);

            var verdict = await EvaluateAsync(CreateSut(), "BG00007", null!, BillCode);

            verdict.ShouldBe("NotEntitled");
        }

        /// <summary>
        /// Nearest wins, terminal then PDV - the same order the catalogue read uses, so the two
        /// cannot drift into disagreeing about what a terminal is allowed to sell.
        /// </summary>
        [Fact]
        public async Task WithNoGroupOnTheTerminal_ThePdvsGroupIsUsed()
        {
            CheckBillEntitlementRequest? asked = null;
            GivenEntitlement(true, r => asked = r);

            var verdict = await EvaluateAsync(CreateSut(), "   ", "BG00001", BillCode);

            verdict.ShouldBe("Entitled");
            asked!.GroupCode.ShouldBe("BG00001");
        }

        /// <summary>
        /// THE CASE THAT DECIDED THE ROLLOUT. No group at either level is not a violation - on the dev
        /// database that is 13 of 17 live terminals and about a third of every payment ever taken.
        /// It resolves to NoCatalogue, it is logged, and MerchantConfiguration is never even asked.
        /// </summary>
        [Fact]
        public async Task WithNoGroupAnywhere_ItIsNoCatalogue_AndNothingIsAsked()
        {
            // Deliberately NO GivenEntitlement here. Under NSubstitute the arrangement call is itself
            // recorded as a received call, so stubbing the RPC would make DidNotReceive fail on the
            // setup rather than on the behaviour - and the point of this test is that the RPC is never
            // reached, so leaving it unstubbed is also the more honest arrangement.
            var verdict = await EvaluateAsync(CreateSut(), null!, "", BillCode);

            verdict.ShouldBe("NoCatalogue");

            // Not awaited: the RPC returns AsyncUnaryCall<T>, which is not a Task, and awaiting the
            // null an unstubbed call yields is a NullReferenceException rather than an assertion.
            MerchantConfigGrpcClient.DidNotReceive().CheckBillEntitlementAsync(
                Arg.Any<CheckBillEntitlementRequest>(), Arg.Any<Metadata>(),
                Arg.Any<DateTime?>(), Arg.Any<CancellationToken>());
        }

        // ------------------------------------------------------------------ the consequence

        /// <summary>
        /// THE INVARIANT: an unentitled bill is refused IF AND ONLY IF the node is configured to
        /// refuse. The decision and the consequence are separate on purpose, so the logs say the same
        /// thing either way and flipping the switch changes nothing about what was observed.
        ///
        /// <para>
        /// Deliberately NOT asserting a particular default. An earlier version of this test asserted
        /// "off, therefore not refused", and it went red the moment the posture was flipped to strict
        /// — which is a test encoding a configuration choice rather than a behaviour. This reads the
        /// configuration the SUT actually sees and asserts the behaviour matches it, so it stays true
        /// on a node that refuses and on a node that only logs.
        /// </para>
        /// </summary>
        [Fact]
        public async Task AnUnentitledBill_IsRefusedExactlyWhenTheNodeIsConfiguredToRefuse()
        {
            GivenEntitlement(false);

            var sut = CreateSut();

            // Read through GetSection rather than the GetValue<T> extension: pulling in
            // Microsoft.Extensions.Configuration here collides with MiniExcelLibs, which is the same
            // clash the call site itself works around by fully qualifying the interface.
            var raw = ServiceProvider
                .GetRequiredService<Microsoft.Extensions.Configuration.IConfiguration>()
                .GetSection("Payment:Entitlement:RejectUnentitledBill").Value;

            // Without this the test degrades silently: a missing key reads as false, takes the
            // permissive branch, and goes green while pinning nothing. The switch is shipped in the
            // host's appsettings.json precisely so an operator can find and move it - assert it is
            // still there, so deleting it fails here rather than in production.
            raw.ShouldNotBeNullOrWhiteSpace(
                "Payment:Entitlement:RejectUnentitledBill must stay present in appsettings.json - " +
                "an absent switch is an invisible switch");

            var configured = bool.Parse(raw);

            var method = typeof(PaymentsAppService).GetMethod(
                "EnforceBillEntitlementAsync", BindingFlags.NonPublic | BindingFlags.Instance);
            method.ShouldNotBeNull("EnforceBillEntitlementAsync was renamed or removed");

            var invoke = new Func<Task>(async () =>
            {
                var task = (Task)method!.Invoke(
                    sut, new object?[] { "BG00007", null, BillCode, Flow, TerminalCode })!;
                await task;
            });

            if (configured)
            {
                var ex = await Should.ThrowAsync<BusinessException>(invoke);
                ex.Code.ShouldBe(PaymentErrorCodes.PAYMENT_BILL_NOT_ENTITLED);
            }
            else
            {
                await Should.NotThrowAsync(invoke);
            }
        }

        /// <summary>
        /// A MerchantConfiguration outage must not become a payment outage: the lookup fails OPEN.
        /// That is the opposite of the house default and is argued at the call site - this check
        /// refuses money and is new, so it is the one place where failing open is the safer error.
        /// </summary>
        [Fact]
        public async Task WhenMerchantConfigurationIsUnreachable_TheBillIsTreatedAsEntitled()
        {
            MerchantConfigGrpcClient
                .CheckBillEntitlementAsync(
                    Arg.Any<CheckBillEntitlementRequest>(), Arg.Any<Metadata>(),
                    Arg.Any<DateTime?>(), Arg.Any<CancellationToken>())
                .Returns(_ => throw new RpcException(new Status(StatusCode.Unavailable, "down")));

            var verdict = await EvaluateAsync(CreateSut(), "BG00007", null!, BillCode);

            verdict.ShouldBe("Entitled");
        }
    }
}
