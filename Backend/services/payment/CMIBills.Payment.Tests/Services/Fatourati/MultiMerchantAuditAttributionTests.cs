// ---------------------------------------------------------------------------------------------
// EPIC 8 / S8.4 — merchant attribution in the audit trail.
//
// The payment ROW already names the merchant (E6/S6.1). What did not was everything written ALONGSIDE
// it: the token carries the BOX's terminal_id, so a log line or an auth-decision record built from the
// session answers "which device" when the question an investigation asks is "which merchant". On a
// standalone terminal those are the same question and nobody noticed; on a box they are not, and
// merchant-level forensics silently collapses to the hardware.
//
// Two write sites, found rather than guessed:
//
//   * PaymentsAppService — one structured attribution line per merchant-bound operation, emitted where
//     BOTH ids are known: PUSH initiate, extractive consultation, extractive create, declarative
//     declare, and the S8.2 last-bill pull.
//   * AuthRequirementEnforcer — the (PDV x mode) decision, which is the single choke point every
//     TPE-initiated flow passes through and the only place a REFUSAL is recorded at all. Before this
//     story it recorded PDV + mode and no terminal, so two merchants on one box under the same PDV were
//     indistinguishable in the audit trail. Its `terminalActorId` argument is rewritten into the
//     RESOLUTION root by the S6.1 binding block, so the merchant the caller NAMED is captured first.
//
// The assertions read the RENDERED line, so they pin the values, not the template.
// ---------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using CMIBills.Payment.Entities.Payments;
using CMIBills.Payment.Enums.Actors;
using CMIBills.Payment.Enums.Authorization;
using CMIBills.Payment.Enums.Payments;
using CMIBills.Payment.Localization;
using CMIBills.Payment.PaymentMethods;
using CMIBills.Payment.Payments;
using CMIBills.Payment.Services.Authorization;
using CMIBills.Payment.Services.Dtos.Payments;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NSubstitute;
using POSAuthClient.Models;
using Shouldly;
using Volo.Abp;
using Xunit;

namespace CMIBills.Payment.Tests.Services.Fatourati
{
    public class MultiMerchantAuditAttributionTests : FatouratiFlowCharacterizationBase
    {
        public MultiMerchantAuditAttributionTests()
        {
            GivenMultiMerchantTopology();
        }

        // =========================================================================================
        // The app-service attribution line.
        // =========================================================================================

        [Fact]
        public async Task ExtractiveCreateOnABox_RecordsBothTheMerchantAndTheBox()
        {
            GivenModeEnabled(PaymentModeCodes.EXTRACTIVE);
            GivenMethodEnabled(PaymentMethodCodes.CARD, PaymentFlowType.Extractive);

            PaymentCreateDto dto;
            using (AsCaller(AuthenticatedTerminalOperator(HostATerminal)))
            {
                dto = await WithUnitOfWorkAsync(() => CreateFlowSut().CreatePaymentAsync(
                    NewCreateRequest(terminalCode: HostedOnA2Code, pdvCode: OtherPdvCode)));
            }

            var line = AttributionLine("CreatePayment");

            line.ShouldContain($"MerchantTerminalId={HostedOnA2Terminal}");
            line.ShouldContain($"SessionTerminalId={HostATerminal}");
            line.ShouldContain("IsHostedOnAnotherTerminal=True");
            line.ShouldContain($"PaymentRef={dto.Reference}");
            line.ShouldContain($"PaymentMode={PaymentModeCodes.EXTRACTIVE}");
        }

        [Fact]
        public async Task ExtractiveCreateOnAStandaloneTerminal_RecordsTheSameIdTwice_AndSaysItIsNotHosted()
        {
            // Not a degenerate case to skip: for the whole fleet today this line is the record that the
            // payment was taken by the device that authenticated, which is worth being able to assert.
            GivenModeEnabled(PaymentModeCodes.EXTRACTIVE);
            GivenMethodEnabled(PaymentMethodCodes.CARD, PaymentFlowType.Extractive);

            using (AsCaller(AuthenticatedTerminalOperator(TerminalActor)))
            {
                await WithUnitOfWorkAsync(() => CreateFlowSut().CreatePaymentAsync(
                    NewCreateRequest(terminalCode: TerminalCode, pdvCode: PdvCode)));
            }

            var line = AttributionLine("CreatePayment");

            line.ShouldContain($"MerchantTerminalId={TerminalActor}");
            line.ShouldContain($"SessionTerminalId={TerminalActor}");
            line.ShouldContain("IsHostedOnAnotherTerminal=False");
        }

        [Fact]
        public async Task ExtractiveConsultationOnABox_IsAttributed_EvenThoughItPersistsNothing()
        {
            // getImpayes banks no row, so the log line is the ONLY record that this box signed a
            // Fatourati call as this merchant.
            GivenModeEnabled(PaymentModeCodes.EXTRACTIVE);

            using (AsCaller(AuthenticatedTerminalOperator(HostATerminal)))
            {
                await WithUnitOfWorkAsync(() => CreateFlowSut().GetFatouratiImpaysAsync(
                    NewImpayesRequest(terminalCode: HostedOnACode, pdvCode: PdvCode)));
            }

            var line = AttributionLine("GetFatouratiImpayes");

            line.ShouldContain($"MerchantTerminalId={HostedOnATerminal}");
            line.ShouldContain($"SessionTerminalId={HostATerminal}");
            line.ShouldContain("IsHostedOnAnotherTerminal=True");
        }

        [Fact]
        public async Task DeclarativeOnABox_IsAttributedToTheMerchant()
        {
            GivenModeEnabled(PaymentModeCodes.DECLARATIVE);
            GivenMethodEnabled(PaymentMethodCodes.CARD, PaymentFlowType.Declarative);
            GivenAggregatorIssuesToken();
            ActorContextService.HasActorAccess(default, default, default).ReturnsForAnyArgs(true);

            PaymentHistoryDto dto;
            using (AsCaller(AuthenticatedTerminalOperator(HostATerminal)))
            {
                dto = await WithUnitOfWorkAsync(() => CreateFlowSut().DeclarePaymentAsync(
                    NewDeclareRequest(terminalCode: HostedOnACode, pdvCode: PdvCode)));
            }

            var line = AttributionLine("DeclarePayment");

            line.ShouldContain($"MerchantTerminalId={HostedOnATerminal}");
            line.ShouldContain($"SessionTerminalId={HostATerminal}");
            line.ShouldContain($"PaymentRef={dto.Reference}");
            line.ShouldContain($"PaymentMode={PaymentModeCodes.DECLARATIVE}");
        }

        [Fact]
        public async Task PushOnABox_RecordsTheBoxItWasProvenAgainst_NotASessionItNeverHad()
        {
            // PUSH is server-to-server and carries no session at all; the box is proven by the serial
            // (S6.3). The attribution therefore names the host the merchant was found to stand on, which
            // is the same fact the other flows record from the token.
            GivenModeEnabled(PaymentModeCodes.TPE_PUSH);
            GivenEnabledPushMethods(NewPaymentMethod(PaymentMethodCodes.CARD));

            var result = await WithUnitOfWorkAsync(() => CreateFlowSut().InitiatePaymentAsync(
                NewInitiateRequest(serialNumber: HostASerial, terminalCode: HostedOnACode, pdvCode: PdvCode)));

            var line = AttributionLine("InitiatePayment");

            line.ShouldContain($"MerchantTerminalId={HostedOnATerminal}");
            line.ShouldContain($"SessionTerminalId={HostATerminal}");
            line.ShouldContain("IsHostedOnAnotherTerminal=True");
            line.ShouldContain($"PaymentRef={result.PaymentReference}");
        }

        [Fact]
        public async Task PushOnAStandaloneTerminal_AttributesTheTerminalToItself()
        {
            GivenModeEnabled(PaymentModeCodes.TPE_PUSH);
            GivenEnabledPushMethods(NewPaymentMethod(PaymentMethodCodes.CARD));

            await WithUnitOfWorkAsync(() => CreateFlowSut().InitiatePaymentAsync(
                NewInitiateRequest(serialNumber: SerialNumber, terminalCode: TerminalCode, pdvCode: PdvCode)));

            var line = AttributionLine("InitiatePayment");

            line.ShouldContain($"MerchantTerminalId={TerminalActor}");
            line.ShouldContain($"SessionTerminalId={TerminalActor}");
            line.ShouldContain("IsHostedOnAnotherTerminal=False");
        }

        // =========================================================================================
        // The auth-decision record.
        // =========================================================================================

        [Fact]
        public void AuthDecision_WhenSatisfied_NamesTheMerchantAndTheBox()
        {
            var recorded = new List<LoggedLine>();
            var enforcer = CreateEnforcer(recorded, auditLogging: true);

            using (AsCallerPrincipal(AuthenticatedTerminalOperator(HostATerminal)))
            {
                enforcer.EnsureSatisfiedAsync(
                    ActorType.Terminal,
                    terminalActorId: HostedOnATerminal,
                    pdvActorId: PdvActor,
                    operatorActorId: OperatorActor,
                    modeCode: PaymentModeCodes.EXTRACTIVE,
                    hostTerminalActorId: HostATerminal).GetAwaiter().GetResult();
            }

            var line = recorded.Single(l => l.Message.StartsWith("Auth requirement satisfied")).Message;

            // The two are DIFFERENT ids on a box, and both are on the line: which merchant the decision
            // was about, and which hardware asked. Before S8.4 neither was on it at all — the record was
            // PDV + mode, so two merchants on one box under the same PDV were indistinguishable.
            line.ShouldContain($"MerchantTerminalId={HostedOnATerminal}");
            line.ShouldContain($"HostTerminalId={HostATerminal}");
        }

        [Fact]
        public void AuthDecision_WhenNoMerchantWasNamed_SaysSo_RatherThanRepeatingTheSessionBackAsOne()
        {
            // This is what makes the capture load-bearing rather than decorative: the enforcer rewrites
            // its terminalActorId argument into the RESOLUTION root, substituting the session's own id
            // when the caller named nothing. Logging that value would assert a merchant the caller never
            // named — on a box, the wrong one.
            var recorded = new List<LoggedLine>();
            var enforcer = CreateEnforcer(recorded, auditLogging: true);

            using (AsCallerPrincipal(AuthenticatedTerminalOperator(HostATerminal)))
            {
                enforcer.EnsureSatisfiedAsync(
                    ActorType.Terminal,
                    terminalActorId: null,
                    pdvActorId: PdvActor,
                    operatorActorId: OperatorActor,
                    modeCode: PaymentModeCodes.EXTRACTIVE).GetAwaiter().GetResult();
            }

            var line = recorded.Single(l => l.Message.StartsWith("Auth requirement satisfied")).Message;

            line.ShouldNotContain($"MerchantTerminalId={HostATerminal}");
            line.ShouldContain("MerchantTerminalId=");
        }

        [Fact]
        public void AuthDecision_WhenRefused_AlsoNamesTheMerchantAndTheBox()
        {
            // The refusal is the line an investigation cares about most, and the only record a denied
            // request leaves behind.
            var recorded = new List<LoggedLine>();
            var enforcer = CreateEnforcer(recorded, auditLogging: false, requireUserAuth: true);

            var terminalOnlyPrincipal = new ClaimsPrincipal(new ClaimsIdentity(
                new[]
                {
                    new Claim("clientType", "ClassicPOS"),
                    new Claim(CMIBills.Authentication.POS.Authentication.POSClaimTypes.TerminalId, HostATerminal.ToString())
                },
                "Test"));

            using (AsCallerPrincipal(terminalOnlyPrincipal))
            {
                Should.Throw<BusinessException>(() => enforcer.EnsureSatisfiedAsync(
                    ActorType.Terminal,
                    terminalActorId: HostedOnATerminal,
                    pdvActorId: PdvActor,
                    operatorActorId: OperatorActor,
                    modeCode: PaymentModeCodes.EXTRACTIVE,
                    hostTerminalActorId: HostATerminal).GetAwaiter().GetResult());
            }

            var line = recorded.Single(l => l.Message.StartsWith("Auth requirement NOT satisfied")).Message;

            line.ShouldContain($"MerchantTerminalId={HostedOnATerminal}");
            line.ShouldContain($"HostTerminalId={HostATerminal}");
        }

        [Fact]
        public void AuthDecision_ForAStandaloneTerminal_LeavesTheHostEmptyRatherThanInventingOne()
        {
            var recorded = new List<LoggedLine>();
            var enforcer = CreateEnforcer(recorded, auditLogging: true);

            using (AsCallerPrincipal(AuthenticatedTerminalOperator(TerminalActor)))
            {
                enforcer.EnsureSatisfiedAsync(
                    ActorType.Terminal,
                    terminalActorId: TerminalActor,
                    pdvActorId: PdvActor,
                    operatorActorId: OperatorActor,
                    modeCode: PaymentModeCodes.EXTRACTIVE).GetAwaiter().GetResult();
            }

            var line = recorded.Single(l => l.Message.StartsWith("Auth requirement satisfied")).Message;

            line.ShouldContain($"MerchantTerminalId={TerminalActor}");
            // A standalone terminal stands on no box, and the record says so instead of repeating itself.
            line.ShouldContain("HostTerminalId=");
            line.ShouldNotContain($"HostTerminalId={TerminalActor}");
        }

        // --- helpers ----------------------------------------------------------------------------------

        /// <summary>The single E8/S8.4 line for one operation. Single, so a duplicate is a failure too.</summary>
        private string AttributionLine(string operation)
        {
            var lines = AppServiceLogs
                .Where(l => l.Message.StartsWith("E8/S8.4") && l.Message.Contains($"Operation={operation}"))
                .ToList();

            lines.Count.ShouldBe(1, $"expected exactly one attribution line for {operation}");
            return lines[0].Message;
        }

        private IDisposable AsCallerPrincipal(ClaimsPrincipal principal) => AsCaller(principal);

        private AuthRequirementEnforcer CreateEnforcer(
            List<LoggedLine> recorded,
            bool auditLogging,
            bool requireUserAuth = false)
        {
            // The data-driven leg is left unconfigured so the legacy clientType rule decides, which keeps
            // this test about the RECORD rather than about resolution.
            var resolver = Substitute.For<IAuthRequirementResolver>();
            resolver.ResolveAsync(
                    Arg.Any<ActorType>(), Arg.Any<Guid?>(), Arg.Any<Guid?>(), Arg.Any<Guid?>(), Arg.Any<string>())
                .Returns((PaymentAuthRequirement?)null);

            var options = Substitute.For<IOptionsMonitor<ConditionalAuthorizationOptions>>();
            options.CurrentValue.Returns(new ConditionalAuthorizationOptions
            {
                Enabled = true,
                AuditLoggingEnabled = auditLogging,
                DefaultRule = new ClientTypeRule { RequireTerminalAuth = true, RequireUserAuth = requireUserAuth },
                Rules = new Dictionary<string, ClientTypeRule>
                {
                    ["ClassicPOS"] = new() { RequireTerminalAuth = true, RequireUserAuth = requireUserAuth }
                }
            });

            var localizer = Substitute.For<IStringLocalizer<PaymentResource>>();
            localizer[Arg.Any<string>()].Returns(ci => new LocalizedString(ci.ArgAt<string>(0), ci.ArgAt<string>(0)));

            return new AuthRequirementEnforcer(
                resolver,
                ServiceProvider.GetService(typeof(Volo.Abp.Security.Claims.ICurrentPrincipalAccessor))
                    as Volo.Abp.Security.Claims.ICurrentPrincipalAccessor,
                options,
                localizer,
                new ListLogger<AuthRequirementEnforcer>(recorded));
        }

        /// <summary>Records the rendered message, like the app service's own recording logger.</summary>
        private sealed class ListLogger<T> : ILogger<T>
        {
            private readonly List<LoggedLine> _lines;

            public ListLogger(List<LoggedLine> lines) => _lines = lines;

            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(
                LogLevel logLevel, EventId eventId, TState state, Exception? exception,
                Func<TState, Exception?, string> formatter)
                => _lines.Add(new LoggedLine(logLevel, formatter(state, exception)));
        }
    }
}
