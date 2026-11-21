// ---------------------------------------------------------------------------------------------
// EPIC 7 — NOTIFICATION. One socket, several merchants.
//
// A TPE holds exactly ONE ntfy WebSocket. That single constraint is what made a multi-merchant box a
// set of sibling rows on one host rather than N independent devices (ADR-001), and it decides
// everything in this file:
//
//   ADR-002  only Hosts and Standalone terminals register notification settings. Every push for a
//            merchant standing on a box is ADDRESSED to the BOX's Actor topic.
//   ADR-003  the topic therefore no longer says which merchant a message is for, so the payload does:
//            (TerminalCode, PdvCode), and nothing else.
//   S7.4     MethodSelection and CancellationRequest come back. What comes back is not evidence.
//
// Three things have to be true at once and the tests are grouped that way:
//   S7.2  the ADDRESS is the host, and the caller — not the notification client — decided that.
//   S7.3  both merchants' messages land on the ONE topic, each carrying its own codes, with zero
//         cross-attribution when they interleave.
//   S7.4  a returned TerminalCode is compared against the payment's own row and the parent link is
//         re-checked; it is never used to look anything up.
//
// STANDALONE IS THE CONTROL. For a standalone terminal the box and the merchant are the same row, so
// the address is the address it always was. Several tests below pin that explicitly rather than
// leaving the Epic 0 baseline to imply it.
// ---------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CMIBills.Payment.Entities.Payments;
using CMIBills.Payment.Enums.Payments;
using CMIBills.Payment.HttpCommunications.Notification;
using CMIBills.Payment.PaymentMethods;
using CMIBills.Payment.Payments;
using CMIBills.Payment.Services.Dtos.HttpCommunications.FatouratiStatus;
using CMIBills.Payment.Services.Dtos.HttpCommunications.Notifications;
using CMIBills.Payment.Services.Dtos.Payments;
using CMIBills.Payment.Services.NotificationApiClients;
using CMIBills.Payment.Tests.Services.Fatourati;
using NSubstitute;
using Shouldly;
using Volo.Abp;
using Xunit;

namespace CMIBills.Payment.Tests.Services.Notifications
{
    public class MultiMerchantNotificationTests : FatouratiFlowCharacterizationBase
    {
        public MultiMerchantNotificationTests()
        {
            GivenMultiMerchantTopology();
            GivenModeEnabled(PaymentModeCodes.TPE_PUSH);
        }

        // =========================================================================================
        // S7.2 — the address is the BOX
        // =========================================================================================

        [Fact]
        public async Task S72_Standalone_PaymentPush_StillGoesToTheTerminalItself()
        {
            // The control. A standalone terminal IS its box, so nothing about Epic 7 may move this one.
            GivenEnabledPushMethods(NewPaymentMethod(PaymentMethodCodes.FATOURATI));

            await WithUnitOfWorkAsync(() => CreateFlowSut().InitiatePaymentAsync(
                NewInitiateRequest(terminalCode: TerminalCode, pdvCode: PdvCode,
                    serialNumber: SerialNumber, paymentMethod: PaymentMethodCodes.FATOURATI)));

            var push = PaymentPushes().ShouldHaveSingleItem();

            push.Address.ShouldBe(TerminalActor.ToString());
            push.Payload.TerminalCode.ShouldBe(SeededExternalTerminalIdOf(TerminalCode));
            push.Payload.PdvCode.ShouldBe(PdvCode);
        }

        [Fact]
        public async Task S72_Hosted_PaymentPush_IsAddressedToTheHostAndDescribesTheMerchant()
        {
            GivenEnabledPushMethods(NewPaymentMethod(PaymentMethodCodes.FATOURATI));

            await WithUnitOfWorkAsync(() => CreateFlowSut().InitiatePaymentAsync(
                NewInitiateRequest(terminalCode: HostedOnACode, pdvCode: PdvCode,
                    serialNumber: HostASerial, paymentMethod: PaymentMethodCodes.FATOURATI)));

            var push = PaymentPushes().ShouldHaveSingleItem();

            // Addressed to the box that holds the socket...
            push.Address.ShouldBe(HostATerminal.ToString());
            push.Address.ShouldNotBe(HostedOnATerminal.ToString(),
                "a hosted row has no notification settings, so its actor id is a topic nobody subscribes to");

            // ...describing the merchant standing on it.
            push.Payload.TerminalCode.ShouldBe(SeededExternalTerminalIdOf(HostedOnACode));
            push.Payload.PdvCode.ShouldBe(PdvCode);
        }

        [Fact]
        public async Task S72_Hosted_MethodSelectionRequest_IsAddressedToTheHostAndDescribesTheMerchant()
        {
            // Two enabled methods and no method named in the request: the flow asks the device to choose.
            GivenEnabledPushMethods(
                NewPaymentMethod(PaymentMethodCodes.CARD),
                NewPaymentMethod(PaymentMethodCodes.FATOURATI));

            var result = await WithUnitOfWorkAsync(() => CreateFlowSut().InitiatePaymentAsync(
                NewInitiateRequest(terminalCode: HostedOnA2Code, pdvCode: OtherPdvCode,
                    serialNumber: HostASerial, paymentMethod: null)));

            result.RequiresMethodSelection.ShouldBeTrue();

            var request = MethodSelectRequests().ShouldHaveSingleItem();

            request.Address.ShouldBe(HostATerminal.ToString());
            request.Payload.TerminalCode.ShouldBe(SeededExternalTerminalIdOf(HostedOnA2Code));
            request.Payload.PdvCode.ShouldBe(OtherPdvCode);
        }

        [Fact]
        public async Task S72_Hosted_StatusPush_IsAddressedToTheHostEvenThoughTheCallbackNamesTheMerchant()
        {
            // The aggregator's server-to-server callback. It names the merchant's terminal — that is how
            // the payment is found — but the notification still has to reach the BOX.
            var payment = HostedPayment(
                reference: "REF_STATUS_1",
                terminalId: HostedOnATerminal,
                terminalCode: HostedOnACode,
                pdvCode: PdvCode,
                status: PaymentStatus.PushedWaitingFatourati);
            await InsertPaymentAsync(payment);

            var result = await WithUnitOfWorkAsync(() => CreateFlowSut().NotifyPaymentStatusAsync(
                new NotifyPaymentStatusDto
                {
                    FatouratiTransactionNumber = "FAT-TX-1",
                    TerminalId = HostedOnACode,
                    PdvCode = PdvCode,
                    TokenRef = payment.TransactionRef,
                    SerialNumber = payment.SerialNumber,
                    TotalAmount = payment.TotalAmount,
                    OrderId = payment.OrderId,
                    TransactionStatus = nameof(PaymentFatouratiStatus.PAID)
                }));

            result.Code.ShouldBe("200");

            var push = StatusPushes().ShouldHaveSingleItem();

            push.Address.ShouldBe(HostATerminal.ToString());
            push.Payload.TerminalCode.ShouldBe(SeededExternalTerminalIdOf(HostedOnACode));
            push.Payload.PdvCode.ShouldBe(PdvCode);
        }

        [Fact]
        public async Task S72_Hosted_CancellationPush_IsAddressedToTheHostAndDescribesTheMerchant()
        {
            var payment = HostedPayment(
                reference: "REF_CANCEL_1",
                terminalId: HostedOnBTerminal,
                terminalCode: HostedOnBCode,
                pdvCode: OtherPdvCode,
                status: PaymentStatus.Initiated);
            await InsertPaymentAsync(payment);

            await WithUnitOfWorkAsync(() => CreateFlowSut().CancelPaymentAsync(new PushCancelRequestDto
            {
                TokenRef = payment.TransactionRef,
                TerminalId = HostedOnBCode,
                PdvCode = OtherPdvCode,
                CreancierId = payment.CreancierId
            }));

            var push = CancellationPushes().ShouldHaveSingleItem();

            push.Address.ShouldBe(HostBTerminal.ToString());
            push.Payload.TerminalCode.ShouldBe(SeededExternalTerminalIdOf(HostedOnBCode));
            push.Payload.PdvCode.ShouldBe(OtherPdvCode);
        }

        [Fact]
        public async Task S72_Standalone_CancellationPush_StillGoesToTheTerminalItself()
        {
            var payment = HostedPayment(
                reference: "REF_CANCEL_2",
                terminalId: TerminalActor,
                terminalCode: TerminalCode,
                pdvCode: PdvCode,
                status: PaymentStatus.Initiated);
            await InsertPaymentAsync(payment);

            await WithUnitOfWorkAsync(() => CreateFlowSut().CancelPaymentAsync(new PushCancelRequestDto
            {
                TokenRef = payment.TransactionRef,
                TerminalId = TerminalCode,
                PdvCode = PdvCode,
                CreancierId = payment.CreancierId
            }));

            CancellationPushes().ShouldHaveSingleItem().Address.ShouldBe(TerminalActor.ToString());
        }

        [Fact]
        public void S72_TheNotificationClientResolvesNothingItself()
        {
            // AC: "the host id is passed in by the caller — no hidden database lookup inside the
            // notification client". A directory dependency on this class would be exactly that lookup,
            // and it would put the box<->merchant decision in a second, invisible place — one that never
            // saw the parent-link check the flow already performed (E6/S6.1).
            var dependencies = typeof(NotificationApiClient)
                .GetConstructors()
                .Single()
                .GetParameters()
                .Select(p => p.ParameterType.Name)
                .ToArray();

            foreach (var dependency in dependencies.Select(d => d.ToLowerInvariant()))
            {
                dependency.ShouldNotContain("terminal");
                dependency.ShouldNotContain("posauth");
                dependency.ShouldNotContain("merchantconfig");
                dependency.ShouldNotContain("repository");
            }

            // And the contract says so in the name a caller reads at the call site.
            foreach (var method in typeof(INotificationApiClient).GetMethods())
            {
                method.GetParameters()[0].Name.ShouldBe("hostTerminalId");
            }
        }

        // =========================================================================================
        // S7.3 — one socket, both merchants, interleaved
        // =========================================================================================

        [Fact]
        public async Task S73_BothMerchantsOnOneBox_ArriveOnTheOneTopic_EachCarryingItsOwnCodes()
        {
            // HOSTED-A1 and HOSTED-A2 stand on the same box and belong to DIFFERENT operators. If the two
            // were the same merchant, "no cross-attribution" would be unfalsifiable.
            SeededParentOperatorCodeOf(PdvCode)
                .ShouldNotBe(SeededParentOperatorCodeOf(OtherPdvCode));

            GivenEnabledPushMethods(NewPaymentMethod(PaymentMethodCodes.FATOURATI));

            const int RoundsPerMerchant = 25;

            // Strictly interleaved: A1, A2, A1, A2, ... Anything that caches the last-resolved merchant,
            // or reuses one payload instance, or addresses the previous terminal, shows up here.
            for (var round = 0; round < RoundsPerMerchant; round++)
            {
                await WithUnitOfWorkAsync(() => CreateFlowSut().InitiatePaymentAsync(
                    NewInitiateRequest(terminalCode: HostedOnACode, pdvCode: PdvCode,
                        serialNumber: HostASerial, paymentMethod: PaymentMethodCodes.FATOURATI)));

                await WithUnitOfWorkAsync(() => CreateFlowSut().InitiatePaymentAsync(
                    NewInitiateRequest(terminalCode: HostedOnA2Code, pdvCode: OtherPdvCode,
                        serialNumber: HostASerial, paymentMethod: PaymentMethodCodes.FATOURATI)));
            }

            var pushes = PaymentPushes();
            pushes.Count.ShouldBe(RoundsPerMerchant * 2);

            // ONE SOCKET: every single message, for either merchant, went to the box.
            pushes.Select(p => p.Address).Distinct().ShouldHaveSingleItem().ShouldBe(HostATerminal.ToString());

            // ZERO CROSS-ATTRIBUTION: each message is checked against the payment it announces, not
            // against a value this test supplied. The payment row is what the request actually created.
            foreach (var push in pushes)
            {
                var announced = ((TpePaymentPushPayload)push.Payload).PaymentReference;
                var payment = await FindPaymentByReferenceAsync(announced);
                payment.ShouldNotBeNull();

                push.Payload.TerminalCode.ShouldBe(SeededExternalTerminalIdOf(payment!.TerminalRef));
                push.Payload.PdvCode.ShouldBe(payment.PdvCode);

                // The merchant is derivable from the pair, and derives to the operator the row settles as.
                SeededParentOperatorCodeOf(push.Payload.PdvCode).ShouldBe(payment.OperatorCode);
            }

            // Both merchants really were served, and neither ever wore the other's codes.
            var byTerminal = pushes.GroupBy(p => p.Payload.TerminalCode).ToDictionary(g => g.Key, g => g.ToList());
            byTerminal.Keys.OrderBy(k => k, StringComparer.Ordinal).ShouldBe(
                new[] { SeededExternalTerminalIdOf(HostedOnACode), SeededExternalTerminalIdOf(HostedOnA2Code) }
                    .OrderBy(k => k, StringComparer.Ordinal));

            byTerminal[SeededExternalTerminalIdOf(HostedOnACode)].Count.ShouldBe(RoundsPerMerchant);
            byTerminal[SeededExternalTerminalIdOf(HostedOnACode)]
                .Select(p => p.Payload.PdvCode).Distinct().ShouldHaveSingleItem().ShouldBe(PdvCode);

            byTerminal[SeededExternalTerminalIdOf(HostedOnA2Code)].Count.ShouldBe(RoundsPerMerchant);
            byTerminal[SeededExternalTerminalIdOf(HostedOnA2Code)]
                .Select(p => p.Payload.PdvCode).Distinct().ShouldHaveSingleItem().ShouldBe(OtherPdvCode);
        }

        [Fact]
        public async Task S73_AllFourMessageTypesForBothMerchants_LandOnTheOneTopic()
        {
            // AC: "a test subscriber, subscribing exactly as the device does, receives all four types for
            // both merchants on the single host topic". The subscriber is a topic, so the assertion is:
            // every message of every type, for either merchant, carries the same address.
            GivenEnabledPushMethods(
                NewPaymentMethod(PaymentMethodCodes.CARD),
                NewPaymentMethod(PaymentMethodCodes.FATOURATI));

            foreach (var (terminalCode, pdvCode) in new[] { (HostedOnACode, PdvCode), (HostedOnA2Code, OtherPdvCode) })
            {
                // 1. MethodSelection — no method named, two enabled.
                await WithUnitOfWorkAsync(() => CreateFlowSut().InitiatePaymentAsync(
                    NewInitiateRequest(terminalCode: terminalCode, pdvCode: pdvCode,
                        serialNumber: HostASerial, paymentMethod: null)));

                // 2. PaymentPush — the QR method, which pushes without calling Fatourati.
                await WithUnitOfWorkAsync(() => CreateFlowSut().InitiatePaymentAsync(
                    NewInitiateRequest(terminalCode: terminalCode, pdvCode: pdvCode,
                        serialNumber: HostASerial, paymentMethod: PaymentMethodCodes.FATOURATI)));

                // 3. PaymentStatusUpdate — the aggregator callback.
                var awaiting = HostedPayment(
                    reference: "REF_S73_STATUS_" + terminalCode,
                    terminalId: TerminalIdOf(terminalCode),
                    terminalCode: terminalCode,
                    pdvCode: pdvCode,
                    status: PaymentStatus.PushedWaitingFatourati);
                await InsertPaymentAsync(awaiting);
                await WithUnitOfWorkAsync(() => CreateFlowSut().NotifyPaymentStatusAsync(new NotifyPaymentStatusDto
                {
                    FatouratiTransactionNumber = "FAT-TX-" + terminalCode,
                    TerminalId = terminalCode,
                    PdvCode = pdvCode,
                    TokenRef = awaiting.TransactionRef,
                    SerialNumber = awaiting.SerialNumber,
                    TotalAmount = awaiting.TotalAmount,
                    OrderId = awaiting.OrderId,
                    TransactionStatus = nameof(PaymentFatouratiStatus.PAID)
                }));

                // 4. CancellationRequest — cancelled from the SI before confirmation.
                var cancellable = HostedPayment(
                    reference: "REF_S73_CANCEL_" + terminalCode,
                    terminalId: TerminalIdOf(terminalCode),
                    terminalCode: terminalCode,
                    pdvCode: pdvCode,
                    status: PaymentStatus.Initiated,
                    tokenRef: "TOK-CANCEL-" + terminalCode);
                await InsertPaymentAsync(cancellable);
                await WithUnitOfWorkAsync(() => CreateFlowSut().CancelPaymentAsync(new PushCancelRequestDto
                {
                    TokenRef = cancellable.TransactionRef,
                    TerminalId = terminalCode,
                    PdvCode = pdvCode,
                    CreancierId = cancellable.CreancierId
                }));
            }

            var everything = MethodSelectRequests().Concat(PaymentPushes())
                .Concat(StatusPushes()).Concat(CancellationPushes())
                .ToList();

            // Four types x two merchants.
            everything.Count.ShouldBe(8);
            everything.Select(m => m.Address).Distinct().ShouldHaveSingleItem().ShouldBe(HostATerminal.ToString());

            foreach (var pdvCode in new[] { PdvCode, OtherPdvCode })
            {
                var forThisMerchant = everything.Where(m => m.Payload.PdvCode == pdvCode).ToList();
                forThisMerchant.Count.ShouldBe(4);
                forThisMerchant.Select(m => m.Payload.TerminalCode).Distinct().ShouldHaveSingleItem();
            }
        }

        // =========================================================================================
        // S7.4 — the return paths. What comes back from a device is not evidence.
        // =========================================================================================

        [Fact]
        public async Task S74_MethodSelection_EchoingASiblingMerchantsTerminal_IsRefusedAndNothingIsSigned()
        {
            // The device is holding HOSTED-A1's transaction and answers for HOSTED-A2 — its own sibling on
            // its own box, so the parent link alone would let this through. The payment row is what stops it.
            var payment = await GivenPaymentAwaitingMethodSelectionAsync(HostedOnACode, HostedOnATerminal, PdvCode);

            GivenMethodEnabled(PaymentMethodCodes.CARD, PaymentFlowType.Push);
            GiveCallerTerminalClaim(HostATerminal);

            BusinessException ex;
            using (AsCaller(AuthenticatedTerminalOperator(HostATerminal)))
            {
                ex = await Should.ThrowAsync<BusinessException>(
                    WithUnitOfWorkAsync(() => CreateFlowSut().GetPaymentDetailsAsync(
                        payment.Reference, PaymentMethodCodes.CARD, SeededExternalTerminalIdOf(HostedOnA2Code))));
            }

            ex.Code.ShouldBe(PaymentErrorCodes.PAYMENT_RETURNED_TERMINAL_MISMATCH);
            ex.Data["TerminalCode"].ShouldBe(SeededExternalTerminalIdOf(HostedOnA2Code));
            ex.Data["ReturnPath"].ShouldBe("MethodSelection");

            Fatourati.Requests.ShouldBeEmpty();
            SecretKeyLookups.ShouldBeEmpty();

            (await FindPaymentByReferenceAsync(payment.Reference))!
                .PaymentStatus.ShouldBe(PaymentStatus.WaitingMethodSelection);
        }

        [Fact]
        public async Task S74_MethodSelection_EchoedFromABoxThatDoesNotCarryThatMerchant_IsRefused()
        {
            // The echo is correct — it IS the payment's terminal. The caller is the problem: a session for
            // HOST-B answering for a merchant that stands on HOST-A. Re-checked at the moment it acts,
            // because no token ever named the hosted terminal in the first place.
            var payment = await GivenPaymentAwaitingMethodSelectionAsync(HostedOnACode, HostedOnATerminal, PdvCode);

            GivenMethodEnabled(PaymentMethodCodes.CARD, PaymentFlowType.Push);
            GiveCallerTerminalClaim(HostBTerminal);

            BusinessException ex;
            using (AsCaller(AuthenticatedTerminalOperator(HostBTerminal)))
            {
                ex = await Should.ThrowAsync<BusinessException>(
                    WithUnitOfWorkAsync(() => CreateFlowSut().GetPaymentDetailsAsync(
                        payment.Reference, PaymentMethodCodes.CARD, SeededExternalTerminalIdOf(HostedOnACode))));
            }

            ex.Code.ShouldBe(PaymentErrorCodes.PAYMENT_TERMINAL_NOT_HOSTED_BY_CALLER);
            ex.Data["HostTerminalId"].ShouldBe(HostATerminal);
            ex.Data["CallerTerminalId"].ShouldBe(HostBTerminal);

            Fatourati.Requests.ShouldBeEmpty();
        }

        [Fact]
        public async Task S74_MethodSelection_EchoedFromItsOwnBox_ProceedsAndTheEchoSteersNothing()
        {
            var payment = await GivenPaymentAwaitingMethodSelectionAsync(HostedOnACode, HostedOnATerminal, PdvCode);

            GivenMethodEnabled(PaymentMethodCodes.CARD, PaymentFlowType.Push);
            GiveCallerTerminalClaim(HostATerminal);

            using (AsCaller(AuthenticatedTerminalOperator(HostATerminal)))
            {
                await WithUnitOfWorkAsync(() => CreateFlowSut().GetPaymentDetailsAsync(
                    payment.Reference, PaymentMethodCodes.CARD, SeededExternalTerminalIdOf(HostedOnACode)));
            }

            // The merchant that was signed for came from the PAYMENT's PDV, not from the echoed code.
            Fatourati.LastRequest.AquereurID.ShouldBe(SeededParentOperatorCodeOf(payment.PdvCode));
            SecretKeyLookups.ShouldAllBe(l => l.AquereurId == SeededParentOperatorCodeOf(payment.PdvCode));
        }

        [Fact]
        public async Task S74_MethodSelection_WithNoEchoAtAll_IsExactlyWhatItWasBeforeEpic7()
        {
            // Additive. Every client built before Epic 7 sends two route segments and nothing else, and a
            // standalone terminal has no reason to start. Same call, same outbound merchant.
            var payment = await GivenPaymentAwaitingMethodSelectionAsync(TerminalCode, TerminalActor, PdvCode);

            GivenMethodEnabled(PaymentMethodCodes.CARD, PaymentFlowType.Push);
            GiveCallerTerminalClaim(TerminalActor);

            using (AsCaller(AuthenticatedTerminalOperator(TerminalActor)))
            {
                await WithUnitOfWorkAsync(() => CreateFlowSut().GetPaymentDetailsAsync(
                    payment.Reference, PaymentMethodCodes.CARD));
            }

            Fatourati.LastRequest.AquereurID.ShouldBe(SeededParentOperatorCodeOf(payment.PdvCode));
        }

        [Fact]
        public async Task S74_Cancellation_EchoingAnotherMerchantsTerminal_CancelsNothing()
        {
            // Checked BEFORE the state transition: the point of S7.4 is that a wrong answer must not move
            // the payment, not merely that it reports an error afterwards.
            var payment = HostedPayment(
                reference: "REF_S74_CANCEL",
                terminalId: HostedOnATerminal,
                terminalCode: HostedOnACode,
                pdvCode: PdvCode,
                status: PaymentStatus.Completed);
            await InsertPaymentAsync(payment);

            GiveCallerTerminalClaim(HostATerminal);

            BusinessException ex;
            using (AsCaller(AuthenticatedTerminalOperator(HostATerminal)))
            {
                ex = await Should.ThrowAsync<BusinessException>(
                    WithUnitOfWorkAsync(() => CreateFlowSut().CancelFromTpeAsync(new TpeCancelRequestDto
                    {
                        PaymentRef = payment.Reference,
                        TerminalCode = SeededExternalTerminalIdOf(HostedOnA2Code)
                    })));
            }

            ex.Code.ShouldBe(PaymentErrorCodes.PAYMENT_RETURNED_TERMINAL_MISMATCH);
            ex.Data["ReturnPath"].ShouldBe("CancellationRequest");

            (await FindPaymentByReferenceAsync(payment.Reference))!
                .PaymentStatus.ShouldBe(PaymentStatus.Completed);
        }

        [Fact]
        public async Task S74_Cancellation_EchoingItsOwnTerminalFromItsOwnBox_IsAccepted()
        {
            var payment = HostedPayment(
                reference: "REF_S74_CANCEL_OK",
                terminalId: HostedOnATerminal,
                terminalCode: HostedOnACode,
                pdvCode: PdvCode,
                status: PaymentStatus.Completed);
            await InsertPaymentAsync(payment);

            GiveCallerTerminalClaim(HostATerminal);

            using (AsCaller(AuthenticatedTerminalOperator(HostATerminal)))
            {
                // Reaches the annulation service (a substitute here) instead of being refused: the guard
                // let a correct answer through.
                await WithUnitOfWorkAsync(() => CreateFlowSut().CancelFromTpeAsync(new TpeCancelRequestDto
                {
                    PaymentRef = payment.Reference,
                    TerminalCode = SeededExternalTerminalIdOf(HostedOnACode)
                }));
            }
        }

        [Fact]
        public async Task S74_Cancellation_WithNoEchoAtAll_IsExactlyWhatItWasBeforeEpic7()
        {
            var payment = HostedPayment(
                reference: "REF_S74_CANCEL_LEGACY",
                terminalId: TerminalActor,
                terminalCode: TerminalCode,
                pdvCode: PdvCode,
                status: PaymentStatus.Completed);
            await InsertPaymentAsync(payment);

            await WithUnitOfWorkAsync(() => CreateFlowSut().CancelFromTpeAsync(new TpeCancelRequestDto
            {
                PaymentRef = payment.Reference
            }));
        }

        // -----------------------------------------------------------------------------------------
        // S7.4 — OMITTING the echo is not a way out of the check.
        //
        // The echo is the only thing a caller can lie about, so comparing it is the only part that
        // depends on the caller sending it. The ROLE and PARENT-LINK re-checks depend on nothing the
        // caller sends: they run against the row the PAYMENT names. If they were skipped along with
        // the comparison, the guard would be opt-in by the very party it guards against, and every
        // refusal recorded above would be one omitted field away from being granted.
        //
        // These four are the same scenarios as above with the field LEFT OUT.
        // -----------------------------------------------------------------------------------------

        [Fact]
        public async Task S74_MethodSelection_WithNoEcho_FromABoxThatDoesNotCarryThatMerchant_IsStillRefused()
        {
            // Identical to S74_MethodSelection_EchoedFromABoxThatDoesNotCarryThatMerchant_IsRefused,
            // except the device sends NOTHING. A session for HOST-B, acting on a merchant that stands
            // on HOST-A. Omitting the field must not buy what naming it correctly could not.
            var payment = await GivenPaymentAwaitingMethodSelectionAsync(HostedOnACode, HostedOnATerminal, PdvCode);

            GivenMethodEnabled(PaymentMethodCodes.CARD, PaymentFlowType.Push);
            GiveCallerTerminalClaim(HostBTerminal);

            BusinessException ex;
            using (AsCaller(AuthenticatedTerminalOperator(HostBTerminal)))
            {
                ex = await Should.ThrowAsync<BusinessException>(
                    WithUnitOfWorkAsync(() => CreateFlowSut().GetPaymentDetailsAsync(
                        payment.Reference, PaymentMethodCodes.CARD)));   // <- no terminalCode argument
            }

            ex.Code.ShouldBe(PaymentErrorCodes.PAYMENT_TERMINAL_NOT_HOSTED_BY_CALLER);
            ex.Data["HostTerminalId"].ShouldBe(HostATerminal);
            ex.Data["CallerTerminalId"].ShouldBe(HostBTerminal);

            // The refused row was named by the DIRECTORY, which is the point: the request carried no
            // terminal code at all, so this value can only have come from the server re-deriving it.
            ex.Data["TerminalCode"].ShouldBe(SeededExternalTerminalIdOf(HostedOnACode));
            ex.Data["PaymentMode"].ShouldBe("MethodSelection");

            Fatourati.Requests.ShouldBeEmpty();
            SecretKeyLookups.ShouldBeEmpty();

            (await FindPaymentByReferenceAsync(payment.Reference))!
                .PaymentStatus.ShouldBe(PaymentStatus.WaitingMethodSelection);
        }

        [Fact]
        public async Task S74_Cancellation_WithNoEcho_FromABoxThatDoesNotCarryThatMerchant_CancelsNothing()
        {
            // The second return path, same omission. Refused BEFORE the state transition.
            var payment = HostedPayment(
                reference: "REF_S74_CANCEL_NOECHO",
                terminalId: HostedOnATerminal,
                terminalCode: HostedOnACode,
                pdvCode: PdvCode,
                status: PaymentStatus.Completed);
            await InsertPaymentAsync(payment);

            GiveCallerTerminalClaim(HostBTerminal);

            BusinessException ex;
            using (AsCaller(AuthenticatedTerminalOperator(HostBTerminal)))
            {
                ex = await Should.ThrowAsync<BusinessException>(
                    WithUnitOfWorkAsync(() => CreateFlowSut().CancelFromTpeAsync(new TpeCancelRequestDto
                    {
                        PaymentRef = payment.Reference   // TerminalCode left null
                    })));
            }

            ex.Code.ShouldBe(PaymentErrorCodes.PAYMENT_TERMINAL_NOT_HOSTED_BY_CALLER);
            ex.Data["HostTerminalId"].ShouldBe(HostATerminal);
            ex.Data["TerminalCode"].ShouldBe(SeededExternalTerminalIdOf(HostedOnACode));
            ex.Data["PaymentMode"].ShouldBe("CancellationRequest");

            (await FindPaymentByReferenceAsync(payment.Reference))!
                .PaymentStatus.ShouldBe(PaymentStatus.Completed);
        }

        [Fact]
        public async Task S74_MethodSelection_WithNoEcho_OnAPaymentWhoseTerminalIsAHost_IsRefused()
        {
            // A payment row pointing at a BOX rather than at a merchant standing on it. It should never
            // be written — S6.2 refuses it on the way in — but if one exists (written before E6, or by a
            // row re-parented since), the return path must not settle it either. The caller here is the
            // box itself, so nothing but the ROLE can refuse this.
            var payment = HostedPayment(
                reference: "REF_S74_HOSTROW",
                terminalId: HostATerminal,
                terminalCode: HostACode,
                pdvCode: PdvCode,
                status: PaymentStatus.WaitingMethodSelection);
            payment.PaymentMethod = null;
            payment.ExternalRef = null;
            await InsertPaymentAsync(payment);

            GivenMethodEnabled(PaymentMethodCodes.CARD, PaymentFlowType.Push);
            GiveCallerTerminalClaim(HostATerminal);

            BusinessException ex;
            using (AsCaller(AuthenticatedTerminalOperator(HostATerminal)))
            {
                ex = await Should.ThrowAsync<BusinessException>(
                    WithUnitOfWorkAsync(() => CreateFlowSut().GetPaymentDetailsAsync(
                        payment.Reference, PaymentMethodCodes.CARD)));   // <- no terminalCode argument
            }

            ex.Code.ShouldBe(PaymentErrorCodes.PAYMENT_TERMINAL_IS_HOST);
            ex.Data["TerminalId"].ShouldBe(HostATerminal.ToString());
            ex.Data["TerminalCode"].ShouldBe(SeededExternalTerminalIdOf(HostACode));
            ex.Data["PaymentMode"].ShouldBe("MethodSelection");

            Fatourati.Requests.ShouldBeEmpty();
            SecretKeyLookups.ShouldBeEmpty();

            (await FindPaymentByReferenceAsync(payment.Reference))!
                .PaymentStatus.ShouldBe(PaymentStatus.WaitingMethodSelection);
        }

        [Fact]
        public async Task S74_MethodSelection_WithNoEcho_OnAStandalonePayment_IsUnaffectedEvenFromAForeignSession()
        {
            // The control for the two above, and the guard against over-tightening. A STANDALONE row has
            // no parent, so there is no parent link to check and the unconditional pass is a no-op — even
            // for a session that belongs to an unrelated box. Whatever the pre-E7 answer was here, it is
            // still the answer; closing THAT gap is a separate story (S0.5), not this one.
            var payment = await GivenPaymentAwaitingMethodSelectionAsync(TerminalCode, TerminalActor, PdvCode);

            GivenMethodEnabled(PaymentMethodCodes.CARD, PaymentFlowType.Push);
            GiveCallerTerminalClaim(HostBTerminal);

            using (AsCaller(AuthenticatedTerminalOperator(HostBTerminal)))
            {
                await WithUnitOfWorkAsync(() => CreateFlowSut().GetPaymentDetailsAsync(
                    payment.Reference, PaymentMethodCodes.CARD));
            }

            // It went through, and signed for the merchant the PAYMENT's PDV resolves to.
            Fatourati.LastRequest.AquereurID.ShouldBe(SeededParentOperatorCodeOf(payment.PdvCode));
        }

        // =========================================================================================
        // fixtures
        // =========================================================================================

        private static Guid TerminalIdOf(string terminalCode) => terminalCode switch
        {
            HostedOnACode => HostedOnATerminal,
            HostedOnA2Code => HostedOnA2Terminal,
            HostedOnBCode => HostedOnBTerminal,
            TerminalCode => TerminalActor,
            _ => throw new ArgumentOutOfRangeException(nameof(terminalCode), terminalCode, "not a seeded terminal")
        };

        /// <summary>
        /// A persisted payment shaped the way the PUSH flow writes one, for the producers that start from
        /// a stored payment rather than from a request.
        /// </summary>
        private Payment.Payments.Payment HostedPayment(
            string reference,
            Guid terminalId,
            string terminalCode,
            string pdvCode,
            PaymentStatus status,
            string tokenRef = "TOK-1")
        {
            return new Payment.Payments.Payment(
                id: Guid.NewGuid(),
                reference: reference,
                totalAmount: 200m,
                externalRef: "FAT-REF-1",
                paymentStatus: status,
                currency: "504",
                paymentMethod: PaymentMethodCodes.FATOURATI,
                paymentMode: PaymentModeCodes.TPE_PUSH,
                transactionRef: tokenRef,
                terminalRef: terminalCode,
                terminalId: terminalId,
                store: "STORE001",
                pdvCode: pdvCode,
                cashierId: "C1",
                qrCode: ValidQrCode,
                serialNumber: string.Empty,
                orderId: "O1",
                creancierId: BillerCode,
                creanceId: BillCode,
                paymentChannel: PaymentConsts.DefaultPaymentChannel,
                operatorCode: SeededParentOperatorCodeOf(pdvCode),
                merchantCode: SeededParentOperatorCodeOf(pdvCode));
        }

        private async Task<Payment.Payments.Payment> GivenPaymentAwaitingMethodSelectionAsync(
            string terminalCode, Guid terminalId, string pdvCode)
        {
            var payment = HostedPayment(
                reference: "REF_S74_" + terminalCode,
                terminalId: terminalId,
                terminalCode: terminalCode,
                pdvCode: pdvCode,
                status: PaymentStatus.WaitingMethodSelection);

            payment.PaymentMethod = null;   // the whole point of WaitingMethodSelection
            payment.ExternalRef = null;

            await InsertPaymentAsync(payment);
            return payment;
        }

        // --- reading what the flow sent ------------------------------------------------------------

        private sealed record SentMessage(string Address, TpePushPayloadBase Payload);

        private IReadOnlyList<SentMessage> Sent<TPayload>(string methodName) where TPayload : TpePushPayloadBase
        {
            return NotificationClient.ReceivedCalls()
                .Where(call => call.GetMethodInfo().Name == methodName)
                .Select(call =>
                {
                    var args = call.GetArguments();
                    return new SentMessage((string)args[0], (TPayload)args[1]);
                })
                .ToList();
        }

        private IReadOnlyList<SentMessage> PaymentPushes() =>
            Sent<TpePaymentPushPayload>(nameof(INotificationApiClient.PushPaymentAsync));

        private IReadOnlyList<SentMessage> MethodSelectRequests() =>
            Sent<TpeMethodSelectPayload>(nameof(INotificationApiClient.RequestPaymentMethodSelectionAsync));

        private IReadOnlyList<SentMessage> StatusPushes() =>
            Sent<TpePaymentStatusPushPayload>(nameof(INotificationApiClient.PushPaymentStatusAsync));

        private IReadOnlyList<SentMessage> CancellationPushes() =>
            Sent<TpeCancellationPushPayload>(nameof(INotificationApiClient.PushCancellationRequestAsync));
    }
}
