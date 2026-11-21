// ---------------------------------------------------------------------------------------------
// EPIC 6 — PAYMENT BINDING. Which terminal a request is allowed to transact as.
//
// The model (ADR-008): role is derived from the data, never stored.
//     PdvId set,  no parent  -> STANDALONE   every terminal in production today
//     no PdvId,   no parent  -> HOST         the physical box; it authenticates, it never settles
//     PdvId set,  parent set -> HOSTED       one merchant standing on a box
//
// The rule this file exists to hold (arch "Authorization model"):
//
//     No token ever names a hosted terminal. The box authenticates and the token carries the BOX.
//     Which merchant a request acts as is named per request, in the body, and must be proven to
//     stand on the box that authenticated — ON EVERY REQUEST, never once at mint time. Revoking a
//     hosted terminal therefore invalidates no token; only this per-request check stops it.
//
// Four stories:
//   S6.1  every entry point verifies hosted.ParentTerminalId == the caller's terminal session
//   S6.2  a payment naming a HOST is refused with its own code — the box does not take money
//   S6.3  PUSH's serial-number guard reads the HOST's serial, because a hosted row's serial is empty
//   S6.4  (scope resolver / TerminalCallerRule — see MultiMerchantPaymentScopeTests)
//
// For a STANDALONE terminal every check here is a no-op, which is the reason the Epic 0 and Epic 1
// characterization suites are expected to stay green to the assertion. Several tests below pin that
// no-op explicitly rather than leaving it to the other files to imply.
//
// RED-FIRST RECORD. Before the S6.1/S6.2/S6.3 production change, run against the code as it stood at
// the end of Epic 5, the cross-box tests in this file failed like this:
//   * the three TPE-initiated flows (extractive impayes, extractive create, declarative) refused the
//     request, but with PAYMENT_AUTH_REQUIREMENT_NOT_SATISFIED, from AuthRequirementEnforcer's
//     session<->terminal binding — which refuses ANY body terminal that is not the claim terminal.
//     That is the same denial for the attack and for the legitimate multi-merchant request, so it is
//     not the check S6.1 asks for: it closes the box's own merchants out along with the attacker's.
//   * PUSH, which carries no terminal session at all, compared the body serial against the HOSTED
//     row's serial — empty — and let a request through on SerialNumber = "". That was the open hole.
//   * naming a HOST was refused as PAYMENT_ACTOR_HIERARCHY_INCONSISTENT, an accident of the box
//     having no PDV rather than a decision about the box.
// ---------------------------------------------------------------------------------------------

using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CMIBills.Payment.Entities.Payments;
using CMIBills.Payment.Enums.Payments;
using CMIBills.Payment.PaymentMethods;
using CMIBills.Payment.Payments;
using CMIBills.Payment.Services.Dtos.Payments;
using CMIBills.POSAuthentication;
using Grpc.Core;
using NSubstitute;
using Shouldly;
using Volo.Abp;
using Xunit;

namespace CMIBills.Payment.Tests.Services.Fatourati
{
    public class MultiMerchantPaymentBindingTests : FatouratiFlowCharacterizationBase
    {
        public MultiMerchantPaymentBindingTests()
        {
            GivenMultiMerchantTopology();
        }

        // =========================================================================================
        // S6.1 — the adversarial case. A session for one box, a request naming another box's merchant.
        // =========================================================================================

        [Fact]
        public async Task S61_ExtractiveImpayes_SessionForOneBox_NamingAnotherBoxsMerchant_IsRefusedBeforeAnythingIsSigned()
        {
            GivenModeEnabled(PaymentModeCodes.EXTRACTIVE);

            // HOST-A authenticated. The body names HOSTED-B1 — a merchant standing on HOST-B.
            var request = NewImpayesRequest(terminalCode: HostedOnBCode, pdvCode: OtherPdvCode);

            BusinessException ex;
            using (AsCaller(AuthenticatedTerminalOperator(HostATerminal)))
            {
                ex = await Should.ThrowAsync<BusinessException>(
                    WithUnitOfWorkAsync(() => CreateFlowSut().GetFatouratiImpaysAsync(request)));
            }

            ex.Code.ShouldBe(PaymentErrorCodes.PAYMENT_TERMINAL_NOT_HOSTED_BY_CALLER);
            ex.Data["TerminalCode"].ShouldBe(HostedOnBCode);
            ex.Data["HostTerminalId"].ShouldBe(HostBTerminal);
            ex.Data["CallerTerminalId"].ShouldBe(HostATerminal);

            Fatourati.Requests.ShouldBeEmpty();
            SecretKeyLookups.ShouldBeEmpty();
            OutboundSoap.ShouldBeEmpty();
        }

        [Fact]
        public async Task S61_ExtractiveCreate_SessionForOneBox_NamingAnotherBoxsMerchant_IsRefusedAndPersistsNothing()
        {
            GivenModeEnabled(PaymentModeCodes.EXTRACTIVE);
            GivenMethodEnabled(PaymentMethodCodes.CARD, PaymentFlowType.Extractive);

            BusinessException ex;
            using (AsCaller(AuthenticatedTerminalOperator(HostATerminal)))
            {
                ex = await Should.ThrowAsync<BusinessException>(
                    WithUnitOfWorkAsync(() => CreateFlowSut().CreatePaymentAsync(
                        NewCreateRequest(terminalCode: HostedOnBCode, pdvCode: OtherPdvCode))));
            }

            ex.Code.ShouldBe(PaymentErrorCodes.PAYMENT_TERMINAL_NOT_HOSTED_BY_CALLER);

            // The row is what every later Fatourati call for this reference would sign as, so "refused"
            // has to mean "nothing was banked", not "nothing was sent".
            (await CountPaymentsAsync()).ShouldBe(0);
        }

        [Fact]
        public async Task S61_Declarative_SessionForOneBox_NamingAnotherBoxsMerchant_IsRefusedBeforeAnyTokenIsIssued()
        {
            GivenModeEnabled(PaymentModeCodes.DECLARATIVE);
            GivenMethodEnabled(PaymentMethodCodes.CARD, PaymentFlowType.Declarative);
            GivenAggregatorIssuesToken();
            ActorContextService.HasActorAccess(default, default, default).ReturnsForAnyArgs(true);

            BusinessException ex;
            using (AsCaller(AuthenticatedTerminalOperator(HostATerminal)))
            {
                ex = await Should.ThrowAsync<BusinessException>(
                    WithUnitOfWorkAsync(() => CreateFlowSut().DeclarePaymentAsync(
                        NewDeclareRequest(terminalCode: HostedOnBCode, pdvCode: OtherPdvCode))));
            }

            ex.Code.ShouldBe(PaymentErrorCodes.PAYMENT_TERMINAL_NOT_HOSTED_BY_CALLER);
            Fatourati.Requests.ShouldBeEmpty();
            (await CountPaymentsAsync()).ShouldBe(0);
            await AggregatorMerchantClient.DidNotReceiveWithAnyArgs()
                .GeneratePaymentTokenAsync(default!, default!, default!);
        }

        [Fact]
        public async Task S61_Push_WithATerminalSessionForOneBox_NamingAnotherBoxsMerchant_IsRefused()
        {
            // PUSH is normally a server-to-server call from the biller platform with no terminal session
            // (see the note in InitiatePaymentAsync), so this is defence in depth rather than the main
            // guard — but if a terminal session IS presented, it binds exactly as it does everywhere else.
            GivenModeEnabled(PaymentModeCodes.TPE_PUSH);
            GivenEnabledPushMethods(NewPaymentMethod(PaymentMethodCodes.CARD));

            BusinessException ex;
            using (AsCaller(AuthenticatedTerminalOperator(HostATerminal)))
            {
                ex = await Should.ThrowAsync<BusinessException>(
                    WithUnitOfWorkAsync(() => CreateFlowSut().InitiatePaymentAsync(
                        NewInitiateRequest(
                            serialNumber: HostBSerial, terminalCode: HostedOnBCode, pdvCode: OtherPdvCode))));
            }

            ex.Code.ShouldBe(PaymentErrorCodes.PAYMENT_TERMINAL_NOT_HOSTED_BY_CALLER);
            (await CountPaymentsAsync()).ShouldBe(0);
        }

        [Fact]
        public async Task S61_Push_WithNoSession_NamingAMerchantOfAnotherBox_IsStoppedByTheBoxSerial()
        {
            // The real PUSH shape: no terminal session. What binds the request to a box there is the
            // serial (S6.3) — the biller platform can name any merchant code it likes, but it has to
            // know the serial of the box that merchant actually stands on.
            GivenModeEnabled(PaymentModeCodes.TPE_PUSH);
            GivenEnabledPushMethods(NewPaymentMethod(PaymentMethodCodes.CARD));

            var ex = await Should.ThrowAsync<BusinessException>(
                WithUnitOfWorkAsync(() => CreateFlowSut().InitiatePaymentAsync(
                    NewInitiateRequest(
                        serialNumber: HostASerial, terminalCode: HostedOnBCode, pdvCode: OtherPdvCode))));

            ex.Code.ShouldBe(PaymentErrorCodes.TERMINAL_SERIAL_NUMBER_MISMATCH);
            ex.Data["SerialNumber"].ShouldBe(HostASerial);
            (await CountPaymentsAsync()).ShouldBe(0);
        }

        [Fact]
        public async Task S61_ExtractiveImpayes_HostedTerminalNamedWithNoTerminalSession_FailsClosed()
        {
            // There is nothing to compare the parent link against, so the request is refused rather than
            // allowed through unchecked. This matters because the TERMINAL leg of the conditional-auth
            // enforcer is configurable per client type: a client type that does not require a terminal
            // session must not thereby acquire the right to name any merchant on any box.
            GivenModeEnabled(PaymentModeCodes.EXTRACTIVE);

            var ex = await Should.ThrowAsync<BusinessException>(
                WithUnitOfWorkAsync(() => CreateFlowSut().GetFatouratiImpaysAsync(
                    NewImpayesRequest(terminalCode: HostedOnACode))));

            ex.Code.ShouldBe(PaymentErrorCodes.PAYMENT_TERMINAL_NOT_HOSTED_BY_CALLER);
            ex.Data["CallerTerminalId"].ShouldBe(string.Empty);
            Fatourati.Requests.ShouldBeEmpty();
            SecretKeyLookups.ShouldBeEmpty();
        }

        // =========================================================================================
        // S6.1 — the door that has to OPEN. A box paying for the merchants that stand on it.
        // =========================================================================================

        [Fact]
        public async Task S61_ExtractiveImpayes_OneBoxTwoMerchants_EachRequestSignsAsItsOwnMerchant()
        {
            // The feature, in one test: one authenticated box, three consultations naming merchant A,
            // then merchant B, then merchant A again — and the outbound merchant identity follows the
            // TUPLE, not the session. This is S9.2 (b) at the unit level.
            GivenModeEnabled(PaymentModeCodes.EXTRACTIVE);

            using (AsCaller(AuthenticatedTerminalOperator(HostATerminal)))
            {
                var sut = CreateFlowSut();
                await WithUnitOfWorkAsync(() => sut.GetFatouratiImpaysAsync(
                    NewImpayesRequest(terminalCode: HostedOnACode, pdvCode: PdvCode)));
                await WithUnitOfWorkAsync(() => sut.GetFatouratiImpaysAsync(
                    NewImpayesRequest(terminalCode: HostedOnA2Code, pdvCode: OtherPdvCode)));
                await WithUnitOfWorkAsync(() => sut.GetFatouratiImpaysAsync(
                    NewImpayesRequest(terminalCode: HostedOnACode, pdvCode: PdvCode)));
            }

            Fatourati.Requests.Select(r => r.AquereurID)
                .ShouldBe(new[] { ParentOperatorCode, ForeignOperatorCode, ParentOperatorCode });

            // And each call was SIGNED with that merchant's key, not merely labelled with its code.
            SecretKeyLookups.Select(l => l.AquereurId)
                .ShouldBe(new[] { ParentOperatorCode, ForeignOperatorCode, ParentOperatorCode });

            OutboundSoap.Count.ShouldBe(3);
            OutboundSoap[0].ShouldContain($"<aquereurID xsi:type=\"soapenc:string\">{ParentOperatorCode}</aquereurID>");
            OutboundSoap[1].ShouldContain($"<aquereurID xsi:type=\"soapenc:string\">{ForeignOperatorCode}</aquereurID>");
            OutboundSoap[2].ShouldContain($"<aquereurID xsi:type=\"soapenc:string\">{ParentOperatorCode}</aquereurID>");
        }

        [Fact]
        public async Task S61_ExtractiveCreate_BoxSessionNamingItsOwnMerchant_BanksThatMerchantAndItsTerminal()
        {
            GivenModeEnabled(PaymentModeCodes.EXTRACTIVE);
            GivenMethodEnabled(PaymentMethodCodes.CARD, PaymentFlowType.Extractive);

            PaymentCreateDto dto;
            using (AsCaller(AuthenticatedTerminalOperator(HostATerminal)))
            {
                dto = await WithUnitOfWorkAsync(() => CreateFlowSut().CreatePaymentAsync(
                    NewCreateRequest(terminalCode: HostedOnA2Code, pdvCode: OtherPdvCode)));
            }

            var payment = await FindPaymentByReferenceAsync(dto.Reference);
            payment.ShouldNotBeNull();

            // The MERCHANT's terminal is what is recorded, not the box that authenticated — otherwise
            // every payment on a multi-merchant box would be attributed to the hardware (S8.4).
            payment!.TerminalId.ShouldBe(HostedOnA2Terminal);
            payment.TerminalId.ShouldNotBe(HostATerminal);
            payment.TerminalRef.ShouldBe(HostedOnA2Code);
            payment.OperatorCode.ShouldBe(ForeignOperatorCode);
            payment.PdvCode.ShouldBe(OtherPdvCode);
        }

        [Fact]
        public async Task S61_Declarative_BoxSessionNamingItsOwnMerchant_SignsAsThatMerchant()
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

            Fatourati.LastRequest.AquereurID.ShouldBe(ParentOperatorCode);
            SecretKeyLookups.ShouldHaveSingleItem();
            SecretKeyLookups[0].AquereurId.ShouldBe(ParentOperatorCode);

            var payment = await FindPaymentByReferenceAsync(dto.Reference);
            payment!.TerminalId.ShouldBe(HostedOnATerminal);
            payment.OperatorCode.ShouldBe(ParentOperatorCode);
        }

        [Fact]
        public async Task S61_ReParentingAMerchantOntoAnotherBox_MovesWhichSessionMayPayForIt()
        {
            // The mutation guard for the whole story: change NOTHING in the request or the session,
            // change only which box the merchant stands on, and the same call flips from allowed to
            // refused. Without this the "allowed" test could be passing for any other reason.
            GivenModeEnabled(PaymentModeCodes.EXTRACTIVE);

            using (AsCaller(AuthenticatedTerminalOperator(HostATerminal)))
            {
                await WithUnitOfWorkAsync(() => CreateFlowSut().GetFatouratiImpaysAsync(
                    NewImpayesRequest(terminalCode: HostedOnACode)));
            }

            Fatourati.Requests.Count.ShouldBe(1);

            GivenTerminalHost(HostedOnACode, HostBTerminal);

            BusinessException ex;
            using (AsCaller(AuthenticatedTerminalOperator(HostATerminal)))
            {
                ex = await Should.ThrowAsync<BusinessException>(
                    WithUnitOfWorkAsync(() => CreateFlowSut().GetFatouratiImpaysAsync(
                        NewImpayesRequest(terminalCode: HostedOnACode))));
            }

            ex.Code.ShouldBe(PaymentErrorCodes.PAYMENT_TERMINAL_NOT_HOSTED_BY_CALLER);
            Fatourati.Requests.Count.ShouldBe(1);
        }

        // =========================================================================================
        // S6.2 — a HOST never settles.
        // =========================================================================================

        [Fact]
        public async Task S62_ExtractiveImpayes_NamingTheBoxItself_IsRefusedWithItsOwnCode()
        {
            GivenModeEnabled(PaymentModeCodes.EXTRACTIVE);

            BusinessException ex;
            using (AsCaller(AuthenticatedTerminalOperator(HostATerminal)))
            {
                ex = await Should.ThrowAsync<BusinessException>(
                    WithUnitOfWorkAsync(() => CreateFlowSut().GetFatouratiImpaysAsync(
                        NewImpayesRequest(terminalCode: HostACode))));
            }

            ex.Code.ShouldBe(PaymentErrorCodes.PAYMENT_TERMINAL_IS_HOST);
            ex.Data["TerminalCode"].ShouldBe(HostACode);

            // The distinctness is the point of the story: not the generic hierarchy failure the box's
            // null PDV would otherwise produce, and not the PUSH flow's terminal/PDV message either.
            ex.Code.ShouldNotBe(PaymentErrorCodes.PAYMENT_ACTOR_HIERARCHY_INCONSISTENT);
            ex.Code.ShouldNotBe(PaymentErrorCodes.PAYMENT_TERMINAL_NOT_LINKED_TO_PDV);
            Fatourati.Requests.ShouldBeEmpty();
            SecretKeyLookups.ShouldBeEmpty();
        }

        [Fact]
        public async Task S62_ExtractiveCreate_NamingTheBoxItself_IsRefusedAndPersistsNothing()
        {
            GivenModeEnabled(PaymentModeCodes.EXTRACTIVE);
            GivenMethodEnabled(PaymentMethodCodes.CARD, PaymentFlowType.Extractive);

            BusinessException ex;
            using (AsCaller(AuthenticatedTerminalOperator(HostATerminal)))
            {
                ex = await Should.ThrowAsync<BusinessException>(
                    WithUnitOfWorkAsync(() => CreateFlowSut().CreatePaymentAsync(
                        NewCreateRequest(terminalCode: HostACode))));
            }

            ex.Code.ShouldBe(PaymentErrorCodes.PAYMENT_TERMINAL_IS_HOST);
            (await CountPaymentsAsync()).ShouldBe(0);
        }

        [Fact]
        public async Task S62_Declarative_NamingTheBoxItself_IsRefused()
        {
            GivenModeEnabled(PaymentModeCodes.DECLARATIVE);
            GivenMethodEnabled(PaymentMethodCodes.CARD, PaymentFlowType.Declarative);
            GivenAggregatorIssuesToken();
            ActorContextService.HasActorAccess(default, default, default).ReturnsForAnyArgs(true);

            BusinessException ex;
            using (AsCaller(AuthenticatedTerminalOperator(HostATerminal)))
            {
                ex = await Should.ThrowAsync<BusinessException>(
                    WithUnitOfWorkAsync(() => CreateFlowSut().DeclarePaymentAsync(
                        NewDeclareRequest(terminalCode: HostACode))));
            }

            ex.Code.ShouldBe(PaymentErrorCodes.PAYMENT_TERMINAL_IS_HOST);
            (await CountPaymentsAsync()).ShouldBe(0);
        }

        [Fact]
        public async Task S62_Push_NamingTheBoxItself_IsRefusedEvenWithTheBoxsOwnCorrectSerial()
        {
            // The serial is right, the mode is enabled, the PDV exists: the ONLY reason this is refused
            // is the role of the row that was named.
            GivenModeEnabled(PaymentModeCodes.TPE_PUSH);
            GivenEnabledPushMethods(NewPaymentMethod(PaymentMethodCodes.CARD));

            var ex = await Should.ThrowAsync<BusinessException>(
                WithUnitOfWorkAsync(() => CreateFlowSut().InitiatePaymentAsync(
                    NewInitiateRequest(serialNumber: HostASerial, terminalCode: HostACode))));

            ex.Code.ShouldBe(PaymentErrorCodes.PAYMENT_TERMINAL_IS_HOST);
            ex.Code.ShouldNotBe(PaymentErrorCodes.TERMINAL_SERIAL_NUMBER_MISMATCH);
            (await CountPaymentsAsync()).ShouldBe(0);
        }

        [Fact]
        public async Task S62_TheHostRejectionIsDecidedByTheRole_NotByWhetherThePdvHappensToResolve()
        {
            // "Asserted independently of the PdvId nullability" (S6.2). The request pairs the box with a
            // PDV that exists and resolves cleanly to a real operator; the null PDV on the box is never
            // compared with anything, because the role decision is taken first.
            GivenModeEnabled(PaymentModeCodes.EXTRACTIVE);

            BusinessException ex;
            using (AsCaller(AuthenticatedTerminalOperator(HostATerminal)))
            {
                ex = await Should.ThrowAsync<BusinessException>(
                    WithUnitOfWorkAsync(() => CreateFlowSut().GetFatouratiImpaysAsync(
                        NewImpayesRequest(terminalCode: HostACode, pdvCode: PdvCode))));
            }

            ex.Code.ShouldBe(PaymentErrorCodes.PAYMENT_TERMINAL_IS_HOST);

            // Nothing about the PDV leg was reported, because nothing about it was consulted.
            ex.Data.Contains("PdvActorId").ShouldBeFalse();
            ex.Data.Contains("TerminalPdvId").ShouldBeFalse();
        }

        // =========================================================================================
        // S6.3 — the PUSH serial guard reads the HOST row.
        // =========================================================================================

        [Fact]
        public async Task S63_Push_NamingAHostedMerchant_ComparesTheSerialOfItsBox()
        {
            GivenModeEnabled(PaymentModeCodes.TPE_PUSH);
            GivenEnabledPushMethods(NewPaymentMethod(PaymentMethodCodes.CARD));

            var result = await WithUnitOfWorkAsync(() => CreateFlowSut().InitiatePaymentAsync(
                NewInitiateRequest(serialNumber: HostASerial, terminalCode: HostedOnACode, pdvCode: PdvCode)));

            var payment = await FindPaymentByReferenceAsync(result.PaymentReference);
            payment.ShouldNotBeNull();

            // Accepted on the BOX's serial, recorded against the MERCHANT's terminal and operator.
            payment!.SerialNumber.ShouldBe(HostASerial);
            payment.TerminalId.ShouldBe(HostedOnATerminal);
            payment.OperatorCode.ShouldBe(ParentOperatorCode);
            Fatourati.LastRequest.AquereurID.ShouldBe(ParentOperatorCode);
        }

        [Fact]
        public async Task S63_Push_NamingAHostedMerchant_WithTheEmptySerialTheRowItselfCarries_IsRefused()
        {
            // The hosted row's own SerialNumber is "" (the SoftPOS pattern). If the guard still read the
            // named row, an empty body serial would match it and the box check would be gone entirely.
            GivenModeEnabled(PaymentModeCodes.TPE_PUSH);
            GivenEnabledPushMethods(NewPaymentMethod(PaymentMethodCodes.CARD));

            var ex = await Should.ThrowAsync<BusinessException>(
                WithUnitOfWorkAsync(() => CreateFlowSut().InitiatePaymentAsync(
                    NewInitiateRequest(serialNumber: string.Empty, terminalCode: HostedOnACode, pdvCode: PdvCode))));

            ex.Code.ShouldBe(PaymentErrorCodes.TERMINAL_SERIAL_NUMBER_MISMATCH);
            (await CountPaymentsAsync()).ShouldBe(0);
        }

        [Fact]
        public async Task S63_Push_NamingAHostedMerchant_WithAnotherBoxsSerial_IsRefused()
        {
            GivenModeEnabled(PaymentModeCodes.TPE_PUSH);
            GivenEnabledPushMethods(NewPaymentMethod(PaymentMethodCodes.CARD));

            var ex = await Should.ThrowAsync<BusinessException>(
                WithUnitOfWorkAsync(() => CreateFlowSut().InitiatePaymentAsync(
                    NewInitiateRequest(serialNumber: HostBSerial, terminalCode: HostedOnACode, pdvCode: PdvCode))));

            ex.Code.ShouldBe(PaymentErrorCodes.TERMINAL_SERIAL_NUMBER_MISMATCH);
            ex.Data["SerialNumber"].ShouldBe(HostBSerial);
            (await CountPaymentsAsync()).ShouldBe(0);
        }

        [Fact]
        public async Task S63_Push_NamingAHostedMerchantWhoseBoxCannotBeResolved_FailsClosed()
        {
            // The serial guard can only be as strong as its ability to find the box. Point the merchant
            // at a host row that does not exist and the payment must be refused, not accepted on an
            // unverified serial.
            GivenModeEnabled(PaymentModeCodes.TPE_PUSH);
            GivenEnabledPushMethods(NewPaymentMethod(PaymentMethodCodes.CARD));
            GivenTerminalHost(HostedOnACode, System.Guid.Parse("cccccccc-cccc-4ccc-8ccc-cccccccccccc"));

            var ex = await Should.ThrowAsync<BusinessException>(
                WithUnitOfWorkAsync(() => CreateFlowSut().InitiatePaymentAsync(
                    NewInitiateRequest(serialNumber: HostASerial, terminalCode: HostedOnACode, pdvCode: PdvCode))));

            ex.Code.ShouldBe(PaymentErrorCodes.PAYMENT_TERMINAL_NOT_FOUND);
            (await CountPaymentsAsync()).ShouldBe(0);
        }

        [Fact]
        public async Task S63_Push_ForAStandaloneTerminal_ResolvesNoHostAndComparesItsOwnSerial()
        {
            // The no-op half of S6.3, pinned rather than assumed: a standalone terminal must not acquire
            // an extra gRPC round trip, and must still be compared against its own registered serial.
            GivenModeEnabled(PaymentModeCodes.TPE_PUSH);
            GivenEnabledPushMethods(NewPaymentMethod(PaymentMethodCodes.CARD));

            var result = await WithUnitOfWorkAsync(
                () => CreateFlowSut().InitiatePaymentAsync(NewInitiateRequest(serialNumber: SerialNumber)));

            (await FindPaymentByReferenceAsync(result.PaymentReference))!.SerialNumber.ShouldBe(SerialNumber);

            // Not awaited: in DidNotReceive mode the substitute returns the default for
            // AsyncUnaryCall<T>, which is null, and awaiting null throws before the assertion runs.
            PosAuthGrpcClient.DidNotReceive().GetTerminalByIdAsync(
                Arg.Any<GetTerminalByIdRequest>(), Arg.Any<Metadata>(),
                Arg.Any<System.DateTime?>(), Arg.Any<CancellationToken>());
        }

        // =========================================================================================
        // D12 — the serial that is PERSISTED is the registered one, not the one the body spelled.
        // The standalone case is re-recorded in AquereurIdFlowDerivationCharacterizationTests; this is
        // the box case, where the registered value belongs to a DIFFERENT row than the merchant's.
        // =========================================================================================

        [Fact]
        public async Task D12_Push_OnABox_PersistsTheBoxSerial_NotTheCasingTheDeviceSent()
        {
            // The merchant row's own serial is empty (the SoftPOS pattern), so the value stored against
            // the payment is the BOX's registered serial — and the box's spelling of it, not the
            // device's.
            GivenModeEnabled(PaymentModeCodes.TPE_PUSH);
            GivenEnabledPushMethods(NewPaymentMethod(PaymentMethodCodes.CARD));

            var result = await WithUnitOfWorkAsync(() => CreateFlowSut().InitiatePaymentAsync(
                NewInitiateRequest(
                    serialNumber: HostASerial.ToLowerInvariant(),
                    terminalCode: HostedOnACode,
                    pdvCode: PdvCode)));

            var payment = await FindPaymentByReferenceAsync(result.PaymentReference);
            payment!.SerialNumber.ShouldBe(HostASerial);
            payment.TerminalId.ShouldBe(HostedOnATerminal);
        }

        [Fact]
        public async Task S63_Push_ForAStandaloneTerminal_WrongSerialStillFailsWithTheSameCodeAsBefore()
        {
            GivenModeEnabled(PaymentModeCodes.TPE_PUSH);
            GivenEnabledPushMethods(NewPaymentMethod(PaymentMethodCodes.CARD));

            var ex = await Should.ThrowAsync<BusinessException>(
                WithUnitOfWorkAsync(() => CreateFlowSut().InitiatePaymentAsync(
                    NewInitiateRequest(serialNumber: HostASerial))));

            ex.Code.ShouldBe(PaymentErrorCodes.TERMINAL_SERIAL_NUMBER_MISMATCH);
            ex.Data["SerialNumber"].ShouldBe(HostASerial);
        }

        // =========================================================================================
        // The no-op for the fleet as it is today.
        // =========================================================================================

        [Fact]
        public async Task StandaloneTerminal_UnderASessionForItself_IsUnaffectedByEveryCheckInThisFile()
        {
            GivenModeEnabled(PaymentModeCodes.EXTRACTIVE);

            using (AsCaller(AuthenticatedTerminalOperator()))
            {
                await WithUnitOfWorkAsync(() => CreateFlowSut().GetFatouratiImpaysAsync(NewImpayesRequest()));
            }

            Fatourati.LastRequest.AquereurID.ShouldBe(ParentOperatorCode);

            // No host lookup happened: a standalone row has no parent to resolve.
            // Not awaited: in DidNotReceive mode the substitute returns the default for
            // AsyncUnaryCall<T>, which is null, and awaiting null throws before the assertion runs.
            PosAuthGrpcClient.DidNotReceive().GetTerminalByIdAsync(
                Arg.Any<GetTerminalByIdRequest>(), Arg.Any<Metadata>(),
                Arg.Any<System.DateTime?>(), Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task StandaloneTerminal_NamedUnderAnotherTerminalsSession_IsStillRefusedByTheExistingBinding()
        {
            // Unchanged behaviour, re-pinned here because Epic 6 edits the very block that enforces it:
            // the session<->terminal binding in AuthRequirementEnforcer still refuses a standalone
            // terminal that is not the caller's own. Only a HOSTED row of the caller's own box is new.
            GivenModeEnabled(PaymentModeCodes.EXTRACTIVE);

            BusinessException ex;
            using (AsCaller(AuthenticatedTerminalOperator(HostATerminal)))
            {
                ex = await Should.ThrowAsync<BusinessException>(
                    WithUnitOfWorkAsync(() => CreateFlowSut().GetFatouratiImpaysAsync(NewImpayesRequest())));
            }

            ex.Code.ShouldBe(PaymentErrorCodes.PAYMENT_AUTH_REQUIREMENT_NOT_SATISFIED);
            Fatourati.Requests.ShouldBeEmpty();
        }
    }
}
