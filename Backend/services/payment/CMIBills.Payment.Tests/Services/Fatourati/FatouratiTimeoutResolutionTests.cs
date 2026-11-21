// ---------------------------------------------------------------------------------------------
//  C4 — the outbound Fatourati timeout is DB-driven, and the value reaches the wire.
//
//  THE DEFECT THESE PIN. IFatouratiApiClient has always accepted `int? timeoutSeconds`, and every
//  synchronous call site passed null — so the timeout in force was whatever FatouratiConnection read
//  out of appsettings at construction (100 s on .132), while a fully built, cached, back-office
//  editable TimeoutConfig governed only the retry and async jobs. Three numbers disagreed:
//
//      appsettings                   100 s   ← what the sync call actually used
//      TimeoutConfigs.DEFAULT (live) 100 s   ← DB-driven, editable, and ignored here
//      TPE app                        30 s   ← the only one the teller feels
//
//  The consequence was measured in production on 2026-09-01: Fatourati took 30.2 s to answer with
//  codeRetour 902, our request completed at 31.2 s, and the app had already given up at 30.06 s — so
//  the terminal saw a bare SocketTimeoutException instead of the error we had correctly produced.
//
//  These tests assert the value lands where it is used, and — just as importantly — that a failure to
//  resolve it reproduces the OLD behaviour exactly rather than failing a payment.
// ---------------------------------------------------------------------------------------------

using System.Threading.Tasks;
using CMIBills.Payment.Entities.Payments;
using CMIBills.Payment.Services.Dtos.Payments;
using Shouldly;
using Xunit;

namespace CMIBills.Payment.Tests.Services.Fatourati
{
    public class FatouratiTimeoutResolutionTests : FatouratiFlowCharacterizationBase
    {
        /// <summary>
        /// Drives one real outbound flow and hands back the timeout the client was called with.
        /// Going through the app service rather than calling the helper directly is the point: it is
        /// the wiring between resolution and use that was missing, not the resolution.
        /// </summary>
        private async Task<int?> TimeoutHandedToFatouratiAsync()
        {
            GivenModeEnabled(PaymentModeCodes.TPE_PUSH);
            GivenEnabledPushMethods(NewPaymentMethod(PaymentMethodCodes.CARD));

            await WithUnitOfWorkAsync(() =>
                CreateFlowSut().InitiatePaymentAsync(NewInitiateRequest()));

            return Fatourati.LastTimeout;
        }

        [Fact]
        public async Task TheResolvedDbTimeout_IsTheValueHandedToTheOutboundCall()
        {
            TimeoutConfigManagerForSut = TimeoutConfigManagerResolving(20);

            (await TimeoutHandedToFatouratiAsync()).ShouldBe(20);
        }

        [Fact]
        public async Task ADifferentDbValue_ProducesADifferentOutboundTimeout()
        {
            // Guards against a hard-coded constant passing the test above by coincidence.
            TimeoutConfigManagerForSut = TimeoutConfigManagerResolving(45);

            (await TimeoutHandedToFatouratiAsync()).ShouldBe(45);
        }

        [Fact]
        public async Task WhenNothingResolves_NullIsPassed_SoAppsettingsStillDecides()
        {
            // The no-regression case, and the default for every other test in the suite: no config
            // row, no cache, nothing enabled -> null -> FatouratiConnection's appsettings value.
            TimeoutConfigManagerForSut = TimeoutConfigManagerThatResolvesNothing();

            (await TimeoutHandedToFatouratiAsync()).ShouldBeNull();
        }

        [Fact]
        public async Task WhenResolutionThrows_ThePaymentStillGoesThrough_WithTheAppsettingsTimeout()
        {
            // TimeoutConfigManager.GetDefaultAsync THROWS when there is no DEFAULT row, which is right
            // for the back office and unacceptable on a payment path. A configuration read must never
            // be able to fail a payment, so the helper swallows it and behaves exactly as before.
            TimeoutConfigManagerForSut = TimeoutConfigManagerThatThrows();

            (await TimeoutHandedToFatouratiAsync()).ShouldBeNull();
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task ANonPositiveDbValue_IsTreatedAsUnset_NotAsGiveUpImmediately(int configured)
        {
            // TimeSpan.FromSeconds(0) downstream would mean "cancel before sending". A zero in the
            // table is a misconfiguration, not an instruction, so it falls back rather than bites.
            TimeoutConfigManagerForSut = TimeoutConfigManagerResolving(configured);

            (await TimeoutHandedToFatouratiAsync()).ShouldBeNull();
        }
    }
}
