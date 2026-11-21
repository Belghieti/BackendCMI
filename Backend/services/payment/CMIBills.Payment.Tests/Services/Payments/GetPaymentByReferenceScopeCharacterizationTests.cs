// ---------------------------------------------------------------------------------------------
// S0.5 — CHARACTERIZATION of PaymentsAppService.GetPaymentByReferenceAsync and its F-17 scope guard
// EnsurePaymentInCallerScopeAsync (PaymentsAppService.Extended.cs:1461-1501).
//
// These tests describe the behaviour of the CURRENT code and are expected to be GREEN. A failure
// means either a real regression or a deliberate change that must be reviewed and re-recorded here.
//
// The guard is exercised against a SUBSTITUTED IAccessibleActorScopeResolver so the scope shape is
// the variable under test. The real resolver (and the fact that it reads the terminal claim off the
// ClaimsPrincipal, not off ICurrentUser) is characterized separately in
// Services/Authorization/AccessibleActorScopeResolverCharacterizationTests.
// ---------------------------------------------------------------------------------------------

using System;
using System.Threading;
using System.Threading.Tasks;
using CMIBills.Payment.Enums.Payments;
using CMIBills.Payment.Services.Authorization;
using NSubstitute;
using Shouldly;
using Volo.Abp;
using Xunit;

namespace CMIBills.Payment.Tests.Services.Payments
{
    public class GetPaymentByReferenceScopeCharacterizationTests : TerminalKeyedReadCharacterizationBase
    {
        private static readonly Guid Terminal = Guid.Parse("88888888-8888-8888-8888-888888888888");
        private static readonly Guid OtherTerminal = Guid.Parse("99999999-9999-9999-9999-999999999999");
        private static readonly Guid PdvActor = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        private static readonly Guid OperatorActor = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

        [Fact]
        public async Task Characterization_GetPaymentByReference_InScopeTerminalCaller_ReturnsTheFullRow()
        {
            var id = Guid.NewGuid();
            await InsertPaymentAsync(NewPayment("REF-IN", Terminal, PaymentStatus.Completed, 1500m, id: id));
            GivenScope(ActorScope.ForActors(new[] { Terminal, PdvActor, OperatorActor }));

            var dto = await WithUnitOfWorkAsync(() => CreateSut().GetPaymentByReferenceAsync("REF-IN"));

            dto.ShouldNotBeNull();
            dto.Id.ShouldBe(id);
            dto.Reference.ShouldBe("REF-IN");
            dto.TerminalId.ShouldBe(Terminal);
            dto.TerminalRef.ShouldBe("TERM001");
            dto.PdvCode.ShouldBe("PDV001");
            dto.TotalAmount.ShouldBe(1500m);
            dto.Currency.ShouldBe("504");
            dto.PaymentStatus.ShouldBe(PaymentStatus.Completed);
            dto.ExternalRef.ShouldBe("FAT-REF-1");
            dto.TransactionRef.ShouldBe("TOK-1");
        }

        [Fact]
        public async Task Characterization_GetPaymentByReference_UnrestrictedCaller_ReadsAnyTerminalsPayment()
        {
            await InsertPaymentAsync(NewPayment("REF-ANY", OtherTerminal));
            GivenScope(ActorScope.Unrestricted);

            var dto = await WithUnitOfWorkAsync(() => CreateSut().GetPaymentByReferenceAsync("REF-ANY"));

            dto.Reference.ShouldBe("REF-ANY");
            dto.TerminalId.ShouldBe(OtherTerminal);
        }

        [Fact]
        public async Task Characterization_GetPaymentByReference_UnrestrictedCaller_AlsoReadsATerminalLessPayment()
        {
            await InsertPaymentAsync(NewPayment("REF-NOTERM", terminalId: null));
            GivenScope(ActorScope.Unrestricted);

            var dto = await WithUnitOfWorkAsync(() => CreateSut().GetPaymentByReferenceAsync("REF-NOTERM"));

            dto.Reference.ShouldBe("REF-NOTERM");
            dto.TerminalId.ShouldBeNull();
        }

        [Fact]
        public async Task Characterization_GetPaymentByReference_OutOfScopePayment_IsHiddenBehindTheExactNotFoundResponse()
        {
            await InsertPaymentAsync(NewPayment("REF-OUT", OtherTerminal));
            GivenScope(ActorScope.ForActors(new[] { Terminal }));

            var hidden = await Should.ThrowAsync<BusinessException>(
                () => WithUnitOfWorkAsync(() => CreateSut().GetPaymentByReferenceAsync("REF-OUT")));

            hidden.Code.ShouldBe(PaymentErrorCodes.PAYMENT_NOT_FOUND);
            hidden.Message.ShouldBe(Localized("Exception:Payment:PaymentNotFound"));
            hidden.Details.ShouldBeNull();
            hidden.Data.Count.ShouldBe(0);

            // Byte-for-byte the same shape as a reference that genuinely does not exist: existence is
            // not disclosed. (Over HTTP both surface as 403 — PAYMENT_NOT_FOUND is not remapped in
            // CMIBillsPaymentModule's AbpExceptionHttpStatusCodeOptions, and ABP defaults
            // IBusinessException to 403.)
            var absent = await Should.ThrowAsync<BusinessException>(
                () => WithUnitOfWorkAsync(() => CreateSut().GetPaymentByReferenceAsync("REF-DOES-NOT-EXIST")));

            hidden.Code.ShouldBe(absent.Code);
            hidden.Message.ShouldBe(absent.Message);
            hidden.Details.ShouldBe(absent.Details);
            hidden.Data.Count.ShouldBe(absent.Data.Count);
        }

        [Fact]
        public async Task Characterization_GetPaymentByReference_TerminalLessPayment_IsHiddenFromEveryBoundedCaller()
        {
            await InsertPaymentAsync(NewPayment("REF-NOTERM", terminalId: null));
            GivenScope(ActorScope.ForActors(new[] { Terminal }));

            var ex = await Should.ThrowAsync<BusinessException>(
                () => WithUnitOfWorkAsync(() => CreateSut().GetPaymentByReferenceAsync("REF-NOTERM")));

            // payment.TerminalId.HasValue is false, so the guard falls through to not-found.
            ex.Code.ShouldBe(PaymentErrorCodes.PAYMENT_NOT_FOUND);
            ex.Data.Count.ShouldBe(0);
        }

        [Fact]
        public async Task Characterization_GetPaymentByReference_EmptyScope_DeniesEverything()
        {
            await InsertPaymentAsync(NewPayment("REF-IN", Terminal));
            GivenScope(ActorScope.Empty);

            var ex = await Should.ThrowAsync<BusinessException>(
                () => WithUnitOfWorkAsync(() => CreateSut().GetPaymentByReferenceAsync("REF-IN")));

            ex.Code.ShouldBe(PaymentErrorCodes.PAYMENT_NOT_FOUND);
            ActorScope.Empty.IsUnrestricted.ShouldBeFalse();
            ActorScope.Empty.ActorIds.ShouldBeEmpty();
        }

        [Theory]
        [InlineData("NOPE")]
        [InlineData("")]
        [InlineData(null)]
        public async Task Characterization_GetPaymentByReference_UnknownBlankOrNullReference_ThrowsNotFoundWithoutConsultingTheScope(string? reference)
        {
            await InsertPaymentAsync(NewPayment("REF-IN", Terminal));
            GivenScope(ActorScope.Unrestricted);

            var ex = await Should.ThrowAsync<BusinessException>(
                () => WithUnitOfWorkAsync(() => CreateSut().GetPaymentByReferenceAsync(reference!)));

            // FindByReferenceAsync does a plain equality with no blank guard (unlike GetPaymentQrCodeAsync,
            // which rejects blanks with PAYMENT_INVALID_REFERENCE), so all three land on not-found.
            ex.Code.ShouldBe(PaymentErrorCodes.PAYMENT_NOT_FOUND);
            ex.Message.ShouldBe(Localized("Exception:Payment:PaymentNotFound"));
            ex.Data.Count.ShouldBe(0);

            await ScopeResolver.DidNotReceiveWithAnyArgs().ResolveForCurrentCallerAsync(default);
        }
    }
}
