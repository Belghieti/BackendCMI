// ---------------------------------------------------------------------------------------------
// S0.5 — CHARACTERIZATION of PaymentsAppService.GetPaymentDetailsAsync as the FOURTH terminal-keyed
// read (PaymentsAppService.Extended.cs:517-592).
//
// These tests describe the behaviour of the CURRENT code and are expected to be GREEN. A failure
// means either a real regression or a deliberate change that must be reviewed and re-recorded here.
//
// The GAP this file used to record is CLOSED — see the DELIBERATE CHANGE note on the two scope tests
// at the bottom. The claim is still what keys the payment-method hierarchy lookup; what is new is that
// the payment must also be inside the caller's actor scope before any of that runs.
// ---------------------------------------------------------------------------------------------

using System;
using System.Linq;
using System.Threading.Tasks;
using CMIBills.Payment.Entities.Payments;
using CMIBills.Payment.Enums.Actors;
using CMIBills.Payment.Enums.Payments;
using CMIBills.Payment.PaymentMethods;
using CMIBills.Payment.Services.Authorization;
using NSubstitute;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Authorization;
using Xunit;

namespace CMIBills.Payment.Tests.Services.Payments
{
    public class PaymentDetailsTerminalClaimCharacterizationTests : TerminalKeyedReadCharacterizationBase
    {
        private static readonly Guid CallerTerminal = Guid.Parse("d0000000-0000-0000-0000-000000000001");
        private static readonly Guid OwningTerminal = Guid.Parse("d0000000-0000-0000-0000-000000000002");
        private static readonly Guid PdvActor = Guid.Parse("d0000000-0000-0000-0000-000000000003");
        private static readonly Guid OperatorActor = Guid.Parse("d0000000-0000-0000-0000-000000000004");

        private void GivenResolvableActorsForTheStoredPayment()
        {
            // The payment's OWN terminal row, STANDALONE — no parent, a PDV. E7/S7.4 re-derives the
            // payment's terminal on every call to this endpoint, so the directory has to be able to
            // answer for it. A standalone row is a no-op for both E6 checks, which is precisely why the
            // ownership GAP recorded below survives the multi-merchant work unchanged.
            GivenTerminal(TerminalResponse(OwningTerminal, PdvActor.ToString()));

            GivenPdvByCode(PdvResponse(PdvActor, OperatorActor));
            GivenOperatorByCode(OperatorResponse(OperatorActor));
            GivenBillerByCode(BillerResponse());
        }

        [Fact]
        public async Task Characterization_GetPaymentDetails_UnknownReference_ThrowsNotFoundBeforeTheClaimIsEvenRead()
        {
            GiveCallerTerminalClaim((string?)null);

            var ex = await Should.ThrowAsync<BusinessException>(
                () => WithUnitOfWorkAsync(() => CreateSut().GetPaymentDetailsAsync("NOPE", PaymentMethodCodes.FATOURATI)));

            // The reference lookup comes first, so a missing claim is not what the caller is told about.
            ex.Code.ShouldBe(PaymentErrorCodes.PAYMENT_NOT_FOUND);
            ex.Data["Reference"].ShouldBe("NOPE");
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("not-a-guid")]
        public async Task Characterization_GetPaymentDetails_MissingOrUnparseableTerminalClaim_ThrowsLocalizedAuthorizationError(string? claim)
        {
            await InsertPaymentAsync(NewPayment("REF-D", OwningTerminal));
            GiveCallerTerminalClaim(claim);

            var ex = await Should.ThrowAsync<AbpAuthorizationException>(
                () => WithUnitOfWorkAsync(() => CreateSut().GetPaymentDetailsAsync("REF-D", PaymentMethodCodes.FATOURATI)));

            ex.Message.ShouldBe(Localized("Exception:Payment:UserNotAutorize"));
            ex.Code.ShouldBeNull();
        }

        [Fact]
        public async Task GetPaymentDetails_AllZerosTerminalClaim_IsRefusedLikeItsTwoSiblingEndpoints()
        {
            // D9 + D10. All three terminal-keyed reads now go through one claim reader, so the all-zeros
            // claim is refused in the same terms everywhere instead of each endpoint deciding for itself.
            // This endpoint used to parse it successfully and carry on using it as the actor key for the
            // payment-method hierarchy lookup.
            await InsertPaymentAsync(NewPayment("REF-D", OwningTerminal));
            GivenResolvableActorsForTheStoredPayment();
            GiveCallerTerminalClaim(Guid.Empty.ToString());

            var ex = await Should.ThrowAsync<AbpAuthorizationException>(
                () => WithUnitOfWorkAsync(() => CreateSut().GetPaymentDetailsAsync("REF-D", PaymentMethodCodes.FATOURATI)));

            ex.Message.ShouldBe(Localized("Exception:Payment:UserNotAutorize"));

            await ActorPaymentMethodRepository.DidNotReceiveWithAnyArgs().FindMethodByCodeAndActorHierarchyAsync(
                default!, default, default, default, default, default);
        }

        [Fact]
        public async Task Characterization_GetPaymentDetails_MethodNotEnabled_ReportsTheCALLERSTerminalNotThePaymentsOwner()
        {
            await InsertPaymentAsync(NewPayment("REF-D", OwningTerminal));
            GiveCallerTerminalClaim(CallerTerminal);
            GivenResolvableActorsForTheStoredPayment();

            // In scope, so D8's guard is passed and the method lookup below is what the test measures.
            GivenScope(ActorScope.ForActors(new[] { CallerTerminal, OwningTerminal, PdvActor, OperatorActor }));

            ActorPaymentMethodRepository
                .FindMethodByCodeAndActorHierarchyAsync(
                    Arg.Any<string>(), Arg.Any<ActorType>(), Arg.Any<Guid?>(), Arg.Any<Guid?>(),
                    Arg.Any<Guid?>(), Arg.Any<PaymentFlowType>())
                .Returns((PaymentMethod?)null);

            var ex = await Should.ThrowAsync<BusinessException>(
                () => WithUnitOfWorkAsync(() => CreateSut().GetPaymentDetailsAsync("REF-D", PaymentMethodCodes.FATOURATI)));

            ex.Code.ShouldBe(PaymentErrorCodes.PAYMENT_PAYMENT_METHOD_NOT_ENABLED);
            ex.Data["PaymentMethod"].ShouldBe(PaymentMethodCodes.FATOURATI);
            ex.Data["PaymentFlow"].ShouldBe(PaymentFlowType.Push.ToString());

            // The terminal reported is the CALLER's: the claim is the lookup key for the method
            // hierarchy, not an ownership assertion about the payment (= OwningTerminal). D8 added an
            // ownership check, and it is the SCOPE that makes it — deliberately, because on a box these
            // two ids differ by design.
            ex.Data["TerminalId"].ShouldBe(CallerTerminal);
            ex.Data["TerminalId"].ShouldNotBe(OwningTerminal);

            // And the hierarchy lookup was keyed on the caller's terminal + the PAYMENT's pdv/operator.
            await ActorPaymentMethodRepository.Received(1).FindMethodByCodeAndActorHierarchyAsync(
                PaymentMethodCodes.FATOURATI, ActorType.Terminal, CallerTerminal, PdvActor, OperatorActor, PaymentFlowType.Push);
        }

        // -----------------------------------------------------------------------------------------
        // DELIBERATE CHANGE — D8 (F-17 family). Re-recorded, not "fixed".
        //
        //   WAS: a single test named ...ForeignTerminalWithASharedMethodConfig_ReadsTheOtherTerminalsImpayes
        //        PINNED the hole: CallerTerminal called /details for a payment owned by OwningTerminal
        //        and was handed that payment's impayés. The claim was read and then never compared with
        //        payment.TerminalId, so any terminal sharing the payment's PDV/operator method
        //        configuration could read another terminal's bill by quoting its reference.
        //   NOW: two tests. Out of scope is answered PAYMENT_NOT_FOUND, in the shape
        //        GetPaymentByReferenceAsync already answers; in scope reads exactly what it read before.
        //   WHY: every sibling by-reference read already went through EnsurePaymentInCallerScopeAsync.
        //        This one did not, which made it the way around all of them.
        //
        // The scope, not the claim, is what decides: on a multi-merchant box the caller's terminal and
        // the payment's terminal are DIFFERENT rows by design, and the box must still read its
        // merchants' payments — which is why the guard asks the scope resolver rather than comparing the
        // claim with payment.TerminalId directly.
        // -----------------------------------------------------------------------------------------

        [Fact]
        public async Task GetPaymentDetails_ForATerminalOutsideTheCallersScope_IsHiddenBehindNotFound()
        {
            var id = Guid.NewGuid();
            await InsertPaymentAsync(NewPayment("REF-D", OwningTerminal, PaymentStatus.Completed, 2500m, id: id));
            GiveCallerTerminalClaim(CallerTerminal);
            GivenResolvableActorsForTheStoredPayment();
            GivenScope(ActorScope.ForActors(new[] { CallerTerminal }));
            ActorPaymentMethodRepository
                .FindMethodByCodeAndActorHierarchyAsync(
                    Arg.Any<string>(), Arg.Any<ActorType>(), Arg.Any<Guid?>(), Arg.Any<Guid?>(),
                    Arg.Any<Guid?>(), Arg.Any<PaymentFlowType>())
                .Returns(NewPaymentMethod(PaymentMethodCodes.FATOURATI));

            var hidden = await Should.ThrowAsync<BusinessException>(
                () => WithUnitOfWorkAsync(() => CreateSut().GetPaymentDetailsAsync("REF-D", PaymentMethodCodes.FATOURATI)));

            hidden.Code.ShouldBe(PaymentErrorCodes.PAYMENT_NOT_FOUND);
            hidden.Message.ShouldBe(Localized("Exception:Payment:PaymentNotFound"));
            hidden.Data.Count.ShouldBe(0);

            // Nothing about the payment leaked and nothing about it moved: no method was selected, no
            // hierarchy was consulted, no Fatourati call was made.
            await ActorPaymentMethodRepository.DidNotReceiveWithAnyArgs().FindMethodByCodeAndActorHierarchyAsync(
                default!, default, default, default, default, default);
            await FatouratiClient.DidNotReceiveWithAnyArgs().GetPaymentDetailsAsync(default!);

            var untouched = await ReadPaymentAsync(id);
            untouched.PaymentStatus.ShouldBe(PaymentStatus.Completed);
            untouched.PaymentMethod.ShouldBe(PaymentMethodCodes.FATOURATI);
        }

        [Fact]
        public async Task GetPaymentDetails_ForATerminalInsideTheCallersScope_ReadsTheStoredImpayes()
        {
            var id = Guid.NewGuid();
            await InsertPaymentAsync(NewPayment("REF-D", OwningTerminal, PaymentStatus.Completed, 2500m, id: id));
            GiveCallerTerminalClaim(CallerTerminal);
            GivenResolvableActorsForTheStoredPayment();

            // A multi-merchant box: the session names CallerTerminal, the payment belongs to a merchant
            // standing on it, and the box's scope carries both.
            GivenScope(ActorScope.ForActors(new[] { CallerTerminal, OwningTerminal, PdvActor, OperatorActor }));

            ActorPaymentMethodRepository
                .FindMethodByCodeAndActorHierarchyAsync(
                    Arg.Any<string>(), Arg.Any<ActorType>(), Arg.Any<Guid?>(), Arg.Any<Guid?>(),
                    Arg.Any<Guid?>(), Arg.Any<PaymentFlowType>())
                .Returns(NewPaymentMethod(PaymentMethodCodes.FATOURATI));

            var response = await WithUnitOfWorkAsync(
                () => CreateSut().GetPaymentDetailsAsync("REF-D", PaymentMethodCodes.FATOURATI));

            response.ShouldNotBeNull();
            response.CodeRetour.ShouldBe("000");
            response.Msg.ShouldBe("QR Code Payment");
            response.MontantTotalTTC.ShouldBe(2500m);
            response.CodeDevise.ShouldBe("504");
            response.GlobalParams.Single(p => p.NomChamp == "token").ValeurChamp.ShouldBe("TOK-1");
            response.GlobalParams.Single(p => p.NomChamp == "qr").ValeurChamp.ShouldBe(ValidQrCode);
            response.GlobalParams.Single(p => p.NomChamp == "billerCode").ValeurChamp.ShouldBe("CRED001");
            response.GlobalParams.Single(p => p.NomChamp == "pdvCode").ValeurChamp.ShouldBe("PDV001");

            // Settled/history payments return the STORED impayés — Fatourati is not called and the
            // external ref is not regenerated.
            await FatouratiClient.DidNotReceiveWithAnyArgs().GetPaymentDetailsAsync(default!);
            var entity = await ReadPaymentAsync(id);
            entity.ExternalRef.ShouldBe("FAT-REF-1");
            entity.PaymentStatus.ShouldBe(PaymentStatus.Completed);
            entity.TerminalId.ShouldBe(OwningTerminal);
        }
    }
}
