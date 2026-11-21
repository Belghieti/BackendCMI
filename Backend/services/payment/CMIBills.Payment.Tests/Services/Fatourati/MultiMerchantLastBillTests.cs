// ---------------------------------------------------------------------------------------------
// EPIC 8 / S8.2 — the last-bill pull on a multi-merchant box.
//
// RetrieveLastBillFatouratiAsync used to read the terminal_id claim, load that terminal and walk its
// PdvId. On a box PdvId is NULL by construction (ADR-004), so the pull died on PAYMENT_INVALID_PDV_ID
// — a message that told the operator to repair a PDV link which is correctly absent. A box is not a
// merchant and has no last bill; one of the merchants standing on it does.
//
// S8.2 makes the merchant nameable, consistently with S8.1's "the box is the unit of reading":
//
//   * no terminalCode  -> the session terminal answers for itself. Every standalone TPE sends this
//                         and is unaffected. A BOX taking this branch is refused for BEING a box.
//   * a terminalCode   -> that row is resolved and put through the same E6 checks the three payment
//                         flows use (S6.2 then S6.1): a box may name only a merchant standing on it.
//
// And the row that gets banked is keyed on the MERCHANT's terminal id, not the session's — the same
// binding E6/S6.1 established for the payment flows, which is what makes the S8.4 attribution and
// the S8.1 history agree with each other.
// ---------------------------------------------------------------------------------------------

using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CMIBills.MerchantConfiguration;
using CMIBills.Payment.Entities.Payments;
using CMIBills.Payment.Enums.Payments;
using CMIBills.Payment.Payments;
using CMIBills.Payment.Services.Dtos.HttpCommunications.Fatourati;
using CMIBills.Payment.Services.Dtos.Payments;
using Grpc.Core;
using NSubstitute;
using Shouldly;
using Volo.Abp;
using Xunit;

namespace CMIBills.Payment.Tests.Services.Fatourati
{
    public class MultiMerchantLastBillTests : FatouratiFlowCharacterizationBase
    {
        private const long HostedOnAExternalId = 50001L;
        private const long HostedOnA2ExternalId = 50002L;

        public MultiMerchantLastBillTests()
        {
            GivenMultiMerchantTopology();

            // The aggregator's last-token call parses ExternalTerminalId as a long, so the two merchants
            // this file drives get numeric ones. Their SERIALS stay empty — that is the real shape of a
            // hosted row and the reason the serial has to come from the box (E6/S6.3).
            GivenTerminalExternalId(HostedOnACode, HostedOnAExternalId.ToString());
            GivenTerminalExternalId(HostedOnA2Code, HostedOnA2ExternalId.ToString());

            WirePdvByIdLookup();
            GivenEnabledPushMethods(NewPaymentMethod(PaymentMethodCodes.FATOURATI));
        }

        // =========================================================================================
        // A box naming one of its merchants.
        // =========================================================================================

        [Fact]
        public async Task ABoxNamingItsOwnMerchant_PullsThatMerchantsBill_AndBanksItAgainstTheMerchant()
        {
            GivenAggregatorLastToken();
            GiveCallerTerminalClaim(HostATerminal);

            PaymentHistoryDto dto;
            using (AsCaller(AuthenticatedTerminalOperator(HostATerminal)))
            {
                dto = await WithUnitOfWorkAsync(() =>
                    CreateFlowSut().RetrieveLastBillFatouratiAsync(HostedOnACode));
            }

            // The row is the MERCHANT's, not the box's. This is the value S8.1 history and S8.4
            // attribution both key on, so getting it wrong here would quietly break both.
            dto.TerminalId.ShouldBe(HostedOnATerminal);
            dto.TerminalId.ShouldNotBe(HostATerminal);
            dto.TotalAmount.ShouldBe(1234.50m);
            dto.TransactionRef.ShouldBe("TOK-1");

            (await CountPaymentsAsync()).ShouldBe(1);
            var entity = await ReadPaymentAsync(dto.Id);
            entity.TerminalId.ShouldBe(HostedOnATerminal);

            // And the aggregator was asked as that merchant — its PDV's ActorCode and its own external
            // terminal id — but with the BOX's serial: a hosted row carries none, and the hardware the
            // aggregator is being asked about is the box (E6/S6.3, applied to this read).
            await AggregatorFatouratiClient.Received(1)
                .GetLastTokenAsync(PdvCode, HostedOnAExternalId, HostASerial);
        }

        [Fact]
        public async Task ABoxNamingItsSecondMerchant_ResolvesThatMerchantsOwnOperator()
        {
            // HOSTED-A2 sits on the same box but under a DIFFERENT operator. If the flow resolved the
            // merchant from anything but the named row, this is the test that notices.
            GivenAggregatorLastToken();
            GiveCallerTerminalClaim(HostATerminal);

            PaymentHistoryDto dto;
            using (AsCaller(AuthenticatedTerminalOperator(HostATerminal)))
            {
                dto = await WithUnitOfWorkAsync(() =>
                    CreateFlowSut().RetrieveLastBillFatouratiAsync(HostedOnA2Code));
            }

            dto.TerminalId.ShouldBe(HostedOnA2Terminal);

            var entity = await ReadPaymentAsync(dto.Id);
            entity.OperatorCode.ShouldBe(SeededParentOperatorCodeOf(OtherPdvCode));
            entity.OperatorCode.ShouldBe(ForeignOperatorCode);
            entity.OperatorCode.ShouldNotBe(ParentOperatorCode);
        }

        // =========================================================================================
        // The refusals.
        // =========================================================================================

        [Fact]
        public async Task ABoxNamingNoMerchant_IsRefusedForBeingABox_NotForHavingNoPdv()
        {
            GivenAggregatorLastToken();
            GiveCallerTerminalClaim(HostATerminal);

            BusinessException ex;
            using (AsCaller(AuthenticatedTerminalOperator(HostATerminal)))
            {
                ex = await Should.ThrowAsync<BusinessException>(
                    WithUnitOfWorkAsync(() => CreateFlowSut().RetrieveLastBillFatouratiAsync()));
            }

            ex.Code.ShouldBe(PaymentErrorCodes.PAYMENT_TERMINAL_IS_HOST);
            ex.Data["TerminalId"].ShouldBe(HostATerminal.ToString());

            await AggregatorFatouratiClient.DidNotReceiveWithAnyArgs().GetLastTokenAsync(default!, default, default);
            (await CountPaymentsAsync()).ShouldBe(0);
        }

        [Fact]
        public async Task ABoxNamingAnotherBoxsMerchant_IsRefused_AndBanksNothing()
        {
            GivenAggregatorLastToken();
            GiveCallerTerminalClaim(HostATerminal);

            BusinessException ex;
            using (AsCaller(AuthenticatedTerminalOperator(HostATerminal)))
            {
                ex = await Should.ThrowAsync<BusinessException>(
                    WithUnitOfWorkAsync(() => CreateFlowSut().RetrieveLastBillFatouratiAsync(HostedOnBCode)));
            }

            ex.Code.ShouldBe(PaymentErrorCodes.PAYMENT_TERMINAL_NOT_HOSTED_BY_CALLER);
            ex.Data["HostTerminalId"].ShouldBe(HostBTerminal);
            ex.Data["CallerTerminalId"].ShouldBe(HostATerminal);

            await AggregatorFatouratiClient.DidNotReceiveWithAnyArgs().GetLastTokenAsync(default!, default, default);
            (await CountPaymentsAsync()).ShouldBe(0);
        }

        [Fact]
        public async Task ABoxNamingAnotherBox_IsRefusedAsAHost()
        {
            GivenAggregatorLastToken();
            GiveCallerTerminalClaim(HostATerminal);

            BusinessException ex;
            using (AsCaller(AuthenticatedTerminalOperator(HostATerminal)))
            {
                ex = await Should.ThrowAsync<BusinessException>(
                    WithUnitOfWorkAsync(() => CreateFlowSut().RetrieveLastBillFatouratiAsync(HostBCode)));
            }

            // S6.2 runs before S6.1, so naming a box is refused for what it is rather than for the
            // parent link it does not have.
            ex.Code.ShouldBe(PaymentErrorCodes.PAYMENT_TERMINAL_IS_HOST);
            (await CountPaymentsAsync()).ShouldBe(0);
        }

        [Fact]
        public async Task AnUnknownTerminalCode_IsRefusedAsAnInvalidTerminal()
        {
            GivenAggregatorLastToken();
            GiveCallerTerminalClaim(HostATerminal);

            BusinessException ex;
            using (AsCaller(AuthenticatedTerminalOperator(HostATerminal)))
            {
                ex = await Should.ThrowAsync<BusinessException>(
                    WithUnitOfWorkAsync(() => CreateFlowSut().RetrieveLastBillFatouratiAsync("NO-SUCH-TERMINAL")));
            }

            ex.Code.ShouldBe(PaymentErrorCodes.PAYMENT_INVALID_TERMINAL);
            ex.Data["TerminalCode"].ShouldBe("NO-SUCH-TERMINAL");
            (await CountPaymentsAsync()).ShouldBe(0);
        }

        // =========================================================================================
        // The standalone fleet — the whole of production today.
        // =========================================================================================

        [Fact]
        public async Task AStandaloneTerminalSendingNoTerminalCode_BehavesExactlyAsBefore()
        {
            GivenAggregatorLastToken();
            GiveCallerTerminalClaim(TerminalActor);

            PaymentHistoryDto dto;
            using (AsCaller(AuthenticatedTerminalOperator(TerminalActor)))
            {
                dto = await WithUnitOfWorkAsync(() => CreateFlowSut().RetrieveLastBillFatouratiAsync());
            }

            dto.TerminalId.ShouldBe(TerminalActor);

            var entity = await ReadPaymentAsync(dto.Id);
            entity.OperatorCode.ShouldBe(ParentOperatorCode);

            // The seeded standalone terminal's own PDV code, external id and serial — the arguments the
            // Epic 0 characterization records for this endpoint.
            await AggregatorFatouratiClient.Received(1).GetLastTokenAsync(PdvCode, 12345L, SerialNumber);
        }

        [Fact]
        public async Task AStandaloneTerminalNamingItself_IsTheSameAnswerAsNamingNothing()
        {
            // The parameter is additive, not a second code path with its own rules: for a row that is
            // its own box, supplying the code and omitting it must land in the same place.
            GivenAggregatorLastToken();
            GiveCallerTerminalClaim(TerminalActor);

            PaymentHistoryDto dto;
            using (AsCaller(AuthenticatedTerminalOperator(TerminalActor)))
            {
                dto = await WithUnitOfWorkAsync(() => CreateFlowSut().RetrieveLastBillFatouratiAsync(TerminalCode));
            }

            dto.TerminalId.ShouldBe(TerminalActor);
            await AggregatorFatouratiClient.Received(1).GetLastTokenAsync(PdvCode, 12345L, SerialNumber);
        }

        [Fact]
        public async Task AStandaloneTerminalNamingSomebodyElsesTerminal_IsRefused()
        {
            // The new parameter must not become a way for one terminal to pull another's bill. The named
            // row is HOSTED, so S6.1 demands its host be the caller — which a standalone terminal is not.
            GivenAggregatorLastToken();
            GiveCallerTerminalClaim(TerminalActor);

            BusinessException ex;
            using (AsCaller(AuthenticatedTerminalOperator(TerminalActor)))
            {
                ex = await Should.ThrowAsync<BusinessException>(
                    WithUnitOfWorkAsync(() => CreateFlowSut().RetrieveLastBillFatouratiAsync(HostedOnACode)));
            }

            ex.Code.ShouldBe(PaymentErrorCodes.PAYMENT_TERMINAL_NOT_HOSTED_BY_CALLER);
            (await CountPaymentsAsync()).ShouldBe(0);
        }

        // =========================================================================================
        // THE SESSION BINDING — S8.2's own gate, not S6.1's.
        //
        // S8.2 put a client-supplied terminalCode on an endpoint that previously read nothing but the
        // terminal_id claim. S6.1 alone does NOT secure that parameter: it asks "does this HOSTED row
        // stand on the caller's box?" and returns "nothing to bind" for every row with no parent —
        // which is the entire standalone fleet. The two tests below are the ones that go red if the
        // binding is ever taken back out; the hosted cases above pass with or without it.
        // =========================================================================================

        [Fact]
        public async Task AStandaloneTerminalNamingANOTHERSTANDALONETerminal_IsRefused_AndLeaksNothing()
        {
            // Both rows are their own box, so every host/hosted rule is a no-op between them and the
            // session binding is the ONLY thing standing between one merchant and another's last bill.
            GivenSecondStandaloneTerminal();
            GivenAggregatorLastToken();
            GiveCallerTerminalClaim(TerminalActor);

            BusinessException ex;
            using (AsCaller(AuthenticatedTerminalOperator(TerminalActor)))
            {
                ex = await Should.ThrowAsync<BusinessException>(
                    WithUnitOfWorkAsync(() => CreateFlowSut().RetrieveLastBillFatouratiAsync(SecondStandaloneCode)));
            }

            ex.Code.ShouldBe(PaymentErrorCodes.PAYMENT_TERMINAL_NOT_HOSTED_BY_CALLER);
            ex.Data["TerminalCode"].ShouldBe(SecondStandaloneCode);
            ex.Data["CallerTerminalId"].ShouldBe(TerminalActor);

            // Refused BEFORE the aggregator is asked anything: the victim's PDV code, external terminal
            // id and serial never leave the service, and no row is banked against them.
            await AggregatorFatouratiClient.DidNotReceiveWithAnyArgs().GetLastTokenAsync(default!, default, default);
            (await CountPaymentsAsync()).ShouldBe(0);
        }

        [Fact]
        public async Task AHostedTerminalNamingItsSiblingOnTheSameBox_IsRefused()
        {
            // Same box, same hardware, different merchant. A merchant's session is not the box's
            // session: only the BOX may name the merchants standing on it.
            GivenAggregatorLastToken();
            GiveCallerTerminalClaim(HostedOnATerminal);

            BusinessException ex;
            using (AsCaller(AuthenticatedTerminalOperator(HostedOnATerminal)))
            {
                ex = await Should.ThrowAsync<BusinessException>(
                    WithUnitOfWorkAsync(() => CreateFlowSut().RetrieveLastBillFatouratiAsync(HostedOnA2Code)));
            }

            ex.Code.ShouldBe(PaymentErrorCodes.PAYMENT_TERMINAL_NOT_HOSTED_BY_CALLER);
            ex.Data["CallerTerminalId"].ShouldBe(HostedOnATerminal);

            await AggregatorFatouratiClient.DidNotReceiveWithAnyArgs().GetLastTokenAsync(default!, default, default);
            (await CountPaymentsAsync()).ShouldBe(0);
        }

        [Fact]
        public async Task ARefusalForNamingAnUnrelatedBox_CarriesAnEmptyHostTerminalId_NotAFabricatedOne()
        {
            // The refused row has no host at all. The audit line says so rather than inventing one —
            // the same convention CallerTerminalId already follows when there is no session.
            GivenSecondStandaloneTerminal();
            GivenAggregatorLastToken();
            GiveCallerTerminalClaim(TerminalActor);

            BusinessException ex;
            using (AsCaller(AuthenticatedTerminalOperator(TerminalActor)))
            {
                ex = await Should.ThrowAsync<BusinessException>(
                    WithUnitOfWorkAsync(() => CreateFlowSut().RetrieveLastBillFatouratiAsync(SecondStandaloneCode)));
            }

            ex.Data["HostTerminalId"].ShouldBe(string.Empty);
        }

        [Fact]
        public async Task ABoxRefusedForBeingABox_DoesNotClaimTheCallerNamedACode()
        {
            // Data["TerminalCode"] is a forensics field. On the no-code branch nobody named a code, so
            // it must not be back-filled with the row's ExternalTerminalId ("DEV-SN-HOST-A" here).
            GivenAggregatorLastToken();
            GiveCallerTerminalClaim(HostATerminal);

            BusinessException ex;
            using (AsCaller(AuthenticatedTerminalOperator(HostATerminal)))
            {
                ex = await Should.ThrowAsync<BusinessException>(
                    WithUnitOfWorkAsync(() => CreateFlowSut().RetrieveLastBillFatouratiAsync()));
            }

            ex.Code.ShouldBe(PaymentErrorCodes.PAYMENT_TERMINAL_IS_HOST);
            ex.Data["TerminalCode"].ShouldBeNull();
            SeededExternalTerminalIdOf(HostACode).ShouldBe("DEV-" + HostASerial);
        }

        // --- fixture --------------------------------------------------------------------------------

        private const string SecondStandaloneCode = "TRM-2";
        private const long SecondStandaloneExternalId = 67890L;
        private static readonly Guid SecondStandaloneTerminal =
            Guid.Parse("cccccccc-cccc-4ccc-8ccc-cccccccccccc");

        /// <summary>
        /// A second terminal that is its OWN box, under the very same PDV and operator as the seeded
        /// one — so a refusal cannot be explained away as "a different merchant is out of reach".
        /// What is out of reach is another terminal's session.
        /// </summary>
        private void GivenSecondStandaloneTerminal()
            => GivenStandaloneTerminal(
                SecondStandaloneCode,
                SecondStandaloneTerminal,
                PdvActor,
                serialNumber: "SN-2",
                externalTerminalId: SecondStandaloneExternalId.ToString());

        /// <summary>
        /// The last-bill flow resolves the merchant's PDV BY ID (the payment flows use by-code), so the
        /// fake directory has to answer that call too — from the same two PDVs the base seeds, keyed on
        /// the actor id the terminal row points at.
        /// </summary>
        private void WirePdvByIdLookup()
        {
            MerchantConfigGrpcClient
                .GetPdvByIdAsync(Arg.Any<GetPdvByIdRequest>(), Arg.Any<Metadata>(),
                    Arg.Any<DateTime?>(), Arg.Any<CancellationToken>())
                .Returns(ci =>
                {
                    var id = ci.Arg<GetPdvByIdRequest>().Id;
                    if (id == PdvActor.ToString()) return UnaryCall(PdvResponse(PdvActor, OperatorActor, PdvCode));
                    if (id == OtherPdvActor.ToString()) return UnaryCall(PdvResponse(OtherPdvActor, ForeignOperatorActor, OtherPdvCode));
                    return UnaryCall<GetPdvByCodeResponse>(null!);
                });
        }

        private void GivenAggregatorLastToken()
        {
            AggregatorFatouratiClient
                .GetLastTokenAsync(Arg.Any<string>(), Arg.Any<long>(), Arg.Any<string>())
                .Returns(new LastTokenResponseDto
                {
                    TerminalId = "TERM001",
                    PdvCode = "PDVX",
                    TokenRef = "TOK-1",
                    TotalAmount = 1234.50m,
                    Currency = "504",
                    PaymentMethod = "QR_CODE_FATOURATI",
                    QrCode = ValidQrCode,
                    MerchantCode = "MERCH001",
                    MerchantLabel = "Merchant Label",
                    Store = "STORE001",
                    CashierId = "C1",
                    OrderId = "O1",
                    CreancierId = "CRED001",
                    CreanceId = "CREANCE001",
                    SerialNumber = "SN-1"
                });
        }
    }
}
