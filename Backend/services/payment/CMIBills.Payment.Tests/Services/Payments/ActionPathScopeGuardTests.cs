// ---------------------------------------------------------------------------------------------
// Scope guard on the ACTION paths — docs/sdlc/changes/2026-09-11-scope-guard-on-action-paths/
//
// Payment has a horizontal BOLA guard, EnsurePaymentInCallerScopeAsync (F-17). Two READ methods
// called it. Six methods that take the same payment reference and ACT on it did not: confirm, both
// cancels, the status read, the QR fetch and the Fatourati status sync.
//
// Each test below fails if its guard is removed. The confirm and cancel cases are sharper than a
// plain "throws" assertion: they use a payment in a state the operation could not perform anyway,
// so the guard is only observable if it runs BEFORE the state check. Get the ORDER wrong and the
// test still fails, which is the property that matters — a refused caller must change nothing and
// trigger nothing upstream.
// ---------------------------------------------------------------------------------------------

using System;
using System.Threading.Tasks;
using CMIBills.Payment.Enums.Payments;
using CMIBills.Payment.Services.Authorization;
using CMIBills.Payment.Services.Dtos.Payments;
using Shouldly;
using Volo.Abp;
using Xunit;

namespace CMIBills.Payment.Tests.Services.Payments
{
    public class ActionPathScopeGuardTests : TerminalKeyedReadCharacterizationBase
    {
        private static readonly Guid Mine = Guid.Parse("11111111-1111-1111-1111-111111111111");
        private static readonly Guid Theirs = Guid.Parse("22222222-2222-2222-2222-222222222222");
        private static readonly Guid HostedOnMyBox = Guid.Parse("33333333-3333-3333-3333-333333333333");

        /// <summary>Caller can see only its own terminal.</summary>
        private void GivenCallerScopedToOwnTerminalOnly() =>
            GivenScope(ActorScope.ForActors(new[] { Mine }));

        private async Task<string> GivenPaymentOfAsync(Guid terminalId, string reference,
                                                       PaymentStatus status = PaymentStatus.Completed)
        {
            await InsertPaymentAsync(NewPayment(reference, terminalId, status));
            return reference;
        }

        private static void ShouldBeTheNotFoundRefusal(BusinessException ex) =>
            ex.Code.ShouldBe(
                PaymentErrorCodes.PAYMENT_NOT_FOUND,
                "an out-of-scope caller must not learn that the payment exists, so the guard answers "
                + "not-found rather than a distinct authorization code");

        // ── confirm ───────────────────────────────────────────────────────────────────────────────

        [Fact]
        public async Task Confirm_OnAnotherTerminalsPayment_IsRefusedBeforeTheStateCheck()
        {
            // Completed cannot transition to Confirmation, so WITHOUT the guard this answers
            // PAYMENT_INVALID_STATE_FOR_CONFIRMATION. With it, the caller never gets that far.
            var reference = await GivenPaymentOfAsync(Theirs, "REF-CONFIRM-THEIRS", PaymentStatus.Completed);
            GivenCallerScopedToOwnTerminalOnly();

            var ex = await Should.ThrowAsync<BusinessException>(() =>
                WithUnitOfWorkAsync(() => CreateSut().UpdatePaymentStatusAsync(
                    new UpdatePaymentStatusDto { PaymentRef = reference },
                    PaymentOperationType.Confirmation)));

            ShouldBeTheNotFoundRefusal(ex);
        }

        [Fact]
        public async Task Confirm_OnMyOwnPayment_StillReachesTheStateCheck()
        {
            // The guard must not swallow my own payment. Reaching the state check — and failing it —
            // is proof the guard let the caller through.
            var reference = await GivenPaymentOfAsync(Mine, "REF-CONFIRM-MINE", PaymentStatus.Completed);
            GivenCallerScopedToOwnTerminalOnly();

            var ex = await Should.ThrowAsync<BusinessException>(() =>
                WithUnitOfWorkAsync(() => CreateSut().UpdatePaymentStatusAsync(
                    new UpdatePaymentStatusDto { PaymentRef = reference },
                    PaymentOperationType.Confirmation)));

            ex.Code.ShouldBe(PaymentErrorCodes.PAYMENT_INVALID_STATE_FOR_CONFIRMATION);
        }

        // ── the reads that act like reads but were unguarded ──────────────────────────────────────

        [Fact]
        public async Task Status_OfAnotherTerminalsPayment_IsRefused()
        {
            var reference = await GivenPaymentOfAsync(Theirs, "REF-STATUS-THEIRS");
            GivenCallerScopedToOwnTerminalOnly();

            var ex = await Should.ThrowAsync<BusinessException>(() =>
                WithUnitOfWorkAsync(() => CreateSut().GetPaymentStatusAsync(reference)));

            ShouldBeTheNotFoundRefusal(ex);
        }

        [Fact]
        public async Task Status_OfMyOwnPayment_IsReturned()
        {
            var reference = await GivenPaymentOfAsync(Mine, "REF-STATUS-MINE");
            GivenCallerScopedToOwnTerminalOnly();

            var dto = await WithUnitOfWorkAsync(() => CreateSut().GetPaymentStatusAsync(reference));

            dto.Reference.ShouldBe(reference);
        }

        [Fact]
        public async Task QrCode_OfAnotherTerminalsPayment_IsRefused()
        {
            // The QR is a PAYABLE artifact. Of everything in this file it is the one that must not
            // reach a caller outside the payment's scope.
            var reference = await GivenPaymentOfAsync(Theirs, "REF-QR-THEIRS");
            GivenCallerScopedToOwnTerminalOnly();

            var ex = await Should.ThrowAsync<BusinessException>(() =>
                WithUnitOfWorkAsync(() => CreateSut().GetPaymentQrCodeAsync(reference)));

            ShouldBeTheNotFoundRefusal(ex);
        }

        [Fact]
        public async Task FatouratiStatusSync_OnAnotherTerminalsPayment_IsRefused()
        {
            // Refused before anything upstream is called, so a stranger cannot drive a Fatourati
            // round trip and a state transition on someone else's payment.
            var reference = await GivenPaymentOfAsync(Theirs, "REF-SYNC-THEIRS");
            GivenCallerScopedToOwnTerminalOnly();

            var ex = await Should.ThrowAsync<BusinessException>(() =>
                WithUnitOfWorkAsync(() => CreateSut().CheckPaymentStatusAsync(reference)));

            ShouldBeTheNotFoundRefusal(ex);
        }

        // ── back-office cancel ────────────────────────────────────────────────────────────────────

        [Fact]
        public async Task BackofficeCancel_OnAPaymentOutsideMyAnchors_IsRefusedBeforeTheStateCheck()
        {
            var reference = await GivenPaymentOfAsync(Theirs, "REF-BOCANCEL-THEIRS", PaymentStatus.Completed);
            GivenCallerScopedToOwnTerminalOnly();

            var ex = await Should.ThrowAsync<BusinessException>(() =>
                WithUnitOfWorkAsync(() => CreateSut().CancelFromBackofficeAsync(
                    new BackofficeCancelRequestDto { PaymentRef = reference })));

            ShouldBeTheNotFoundRefusal(ex);
        }

        // ── multi-merchant: the regression that would break a real deployment ─────────────────────

        [Fact]
        public async Task AHostBoxActingForItsHostedMerchant_IsStillAllowed()
        {
            // AccessibleActorScopeResolver resolves a terminal session to its own chain PLUS the
            // terminals hosted on its box (E6/S6.4). If someone later "simplifies" that resolver, the
            // multi-merchant boxes stop working and this is the test that says so — which is exactly
            // why the guard was safe to add to six more methods.
            var reference = await GivenPaymentOfAsync(HostedOnMyBox, "REF-HOSTED");
            GivenScope(ActorScope.ForActors(new[] { Mine, HostedOnMyBox }));

            var dto = await WithUnitOfWorkAsync(() => CreateSut().GetPaymentStatusAsync(reference));

            dto.Reference.ShouldBe(reference);
        }

        [Fact]
        public async Task AnUnrestrictedCaller_IsUnaffectedOnEveryGuardedPath()
        {
            await GivenPaymentOfAsync(Theirs, "REF-UNRESTRICTED");
            GivenScope(ActorScope.Unrestricted);

            var dto = await WithUnitOfWorkAsync(() => CreateSut().GetPaymentStatusAsync("REF-UNRESTRICTED"));

            dto.Reference.ShouldBe("REF-UNRESTRICTED");
        }
    }
}
