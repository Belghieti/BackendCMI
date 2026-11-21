// ---------------------------------------------------------------------------------------------
// S0.5 — CHARACTERIZATION of PaymentsAppService.GetPaymentHistoryAsync.
//
// These tests describe the behaviour of the CURRENT code (PaymentsAppService.Extended.cs:1177-1193,
// PaymentManager.Extended.cs:20-50, EfCorePaymentRepository.Extended.cs:125-219). They are expected
// to be GREEN. A failure means either a real regression or a deliberate change that must be
// reviewed and re-recorded here — never "fix the test to match the new behaviour" without that.
//
// The load-bearing assertions are the NON-EMPTY ones: the regression this endpoint is exposed to is
// returning TotalCount == 0 / an empty page as a successful 200 when the terminal key stops matching.
// ---------------------------------------------------------------------------------------------

using System;
using System.Linq;
using System.Threading.Tasks;
using CMIBills.Payment.Entities.Payments;
using CMIBills.Payment.Enums.Payments;
using CMIBills.Payment.Payments;
using CMIBills.Payment.Services.Dtos.Payments;
using NSubstitute;
using Shouldly;
using Volo.Abp.Authorization;
using Xunit;

namespace CMIBills.Payment.Tests.Services.Payments
{
    public class PaymentHistoryCharacterizationTests : TerminalKeyedReadCharacterizationBase
    {
        private static readonly Guid Terminal = Guid.Parse("11111111-1111-1111-1111-111111111111");
        private static readonly Guid OtherTerminal = Guid.Parse("22222222-2222-2222-2222-222222222222");
        private static readonly Guid ThirdTerminal = Guid.Parse("33333333-3333-3333-3333-333333333333");

        // -----------------------------------------------------------------------------------------
        // Terminal keying
        // -----------------------------------------------------------------------------------------

        [Fact]
        public async Task Characterization_GetPaymentHistory_ReturnsExactlyTheRowsWhoseTerminalIdMatchesTheClaim()
        {
            await InsertPaymentAsync(NewPayment("R1", Terminal));
            await InsertPaymentAsync(NewPayment("R2", Terminal));
            await InsertPaymentAsync(NewPayment("R3", Terminal));
            await InsertPaymentAsync(NewPayment("X1", OtherTerminal));
            await InsertPaymentAsync(NewPayment("X2", OtherTerminal));

            GiveCallerTerminalClaim(Terminal);

            var result = await WithUnitOfWorkAsync(() => CreateSut().GetPaymentHistoryAsync(new GetPaymentHistoryInput()));

            result.TotalCount.ShouldBe(3);
            result.Items.Count.ShouldBe(3);
            result.Items.Select(i => i.Reference).OrderBy(r => r).ShouldBe(new[] { "R1", "R2", "R3" });
            result.Items.ShouldAllBe(i => i.TerminalId == Terminal);
        }

        [Fact]
        public async Task Characterization_GetPaymentHistory_ForATerminalWithNoRows_ReturnsEmptySuccessNotAnError()
        {
            await InsertPaymentAsync(NewPayment("X1", OtherTerminal));

            GiveCallerTerminalClaim(Terminal);

            var result = await WithUnitOfWorkAsync(() => CreateSut().GetPaymentHistoryAsync(new GetPaymentHistoryInput()));

            // Today this is a plain 200 with nothing in it — the exact shape the terminal-scoping
            // regression produces. Recorded so the non-empty assertions above stay meaningful.
            result.TotalCount.ShouldBe(0);
            result.Items.ShouldBeEmpty();
        }

        // -----------------------------------------------------------------------------------------
        // DELIBERATE CHANGE — D9. Re-recorded, not "fixed".
        //
        //   WAS: named ..._AllZerosTerminalClaim_ReturnsEveryPaymentInTheTable, and it asserted exactly
        //        that: five payments across three terminals, all returned with a 200. Guid.TryParse
        //        succeeds on the all-zeros GUID, so the format check passed, and both repository queries
        //        are guarded by `if (terminalId != Guid.Empty)` — the terminal predicate was skipped and
        //        the "history" became the whole table.
        //   NOW: the same claim is refused with the same authorization error as a blank or malformed one.
        //   WHY: an id that matches no terminal is not a scope, it is the absence of one. The repository
        //        guard is left alone on purpose (see IAccessibleActorScopeResolver): the claim is
        //        rejected where it is READ, not silently rewritten deep inside a query.
        // -----------------------------------------------------------------------------------------
        [Fact]
        public async Task GetPaymentHistory_AllZerosTerminalClaim_IsRefusedInsteadOfReturningEveryPayment()
        {
            await InsertPaymentAsync(NewPayment("R1", Terminal));
            await InsertPaymentAsync(NewPayment("R2", Terminal));
            await InsertPaymentAsync(NewPayment("X1", OtherTerminal));
            await InsertPaymentAsync(NewPayment("X2", OtherTerminal));
            await InsertPaymentAsync(NewPayment("Y1", ThirdTerminal));

            GiveCallerTerminalClaim(Guid.Empty.ToString());

            var ex = await Should.ThrowAsync<AbpAuthorizationException>(
                () => WithUnitOfWorkAsync(() => CreateSut().GetPaymentHistoryAsync(new GetPaymentHistoryInput())));

            // Indistinguishable from a blank or malformed claim, which is what it is.
            ex.Message.ShouldBe("Terminal ID claim is missing or invalid.");

            // The rows are all still there — nothing was filtered, the caller was simply never served.
            (await CountPaymentsAsync()).ShouldBe(5);

            // And the scope resolver was never asked to widen a box around an id that names nothing.
            await ScopeResolver.DidNotReceiveWithAnyArgs().ResolveBoxTerminalIdsAsync(default, default);
        }

        // -----------------------------------------------------------------------------------------
        // Claim validation
        // -----------------------------------------------------------------------------------------

        [Fact]
        public async Task Characterization_GetPaymentHistory_MissingTerminalClaim_ThrowsHardCodedEnglishAuthorizationError()
        {
            GiveCallerTerminalClaim((string?)null);

            var ex = await Should.ThrowAsync<AbpAuthorizationException>(
                () => WithUnitOfWorkAsync(() => CreateSut().GetPaymentHistoryAsync(new GetPaymentHistoryInput())));

            // Unlike its siblings this message is NOT localized — it is a literal in the app service.
            ex.Message.ShouldBe("Terminal ID claim is missing or invalid.");
            ex.Code.ShouldBeNull();
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("not-a-guid")]
        public async Task Characterization_GetPaymentHistory_BlankOrUnparseableTerminalClaim_ThrowsTheSameError(string claim)
        {
            await InsertPaymentAsync(NewPayment("R1", Terminal));
            GiveCallerTerminalClaim(claim);

            var ex = await Should.ThrowAsync<AbpAuthorizationException>(
                () => WithUnitOfWorkAsync(() => CreateSut().GetPaymentHistoryAsync(new GetPaymentHistoryInput())));

            // Blank and malformed are indistinguishable to the caller.
            ex.Message.ShouldBe("Terminal ID claim is missing or invalid.");
        }

        // -----------------------------------------------------------------------------------------
        // Paging
        // -----------------------------------------------------------------------------------------

        [Fact]
        public async Task Characterization_GetPaymentHistory_TotalCountIsTheUnpagedFilteredCount()
        {
            for (var i = 0; i < 25; i++)
            {
                await InsertPaymentAsync(NewPayment("R" + i.ToString("00"), Terminal));
            }

            GiveCallerTerminalClaim(Terminal);

            var result = await WithUnitOfWorkAsync(() => CreateSut().GetPaymentHistoryAsync(
                new GetPaymentHistoryInput { MaxResultCount = 10, SkipCount = 0 }));

            result.TotalCount.ShouldBe(25);
            result.Items.Count.ShouldBe(10);
        }

        [Fact]
        public async Task Characterization_GetPaymentHistory_MaxResultCountZero_ReturnsNonZeroTotalCountWithAnEmptyPage()
        {
            await InsertPaymentAsync(NewPayment("R1", Terminal));
            await InsertPaymentAsync(NewPayment("R2", Terminal));
            await InsertPaymentAsync(NewPayment("R3", Terminal));

            GiveCallerTerminalClaim(Terminal);

            // MaxResultCount = 0 is reachable on a direct app-service call; the [Range] validation on
            // PagedResultRequestDto only runs at the MVC boundary.
            var result = await WithUnitOfWorkAsync(() => CreateSut().GetPaymentHistoryAsync(
                new GetPaymentHistoryInput { MaxResultCount = 0 }));

            result.TotalCount.ShouldBe(3);
            result.Items.ShouldBeEmpty();
        }

        // -----------------------------------------------------------------------------------------
        // Sorting
        // -----------------------------------------------------------------------------------------

        [Fact]
        public async Task Characterization_GetPaymentHistory_DefaultSortIsCreationTimeDescending()
        {
            await SeedThreeWithDistinctCreationTimesAsync();
            GiveCallerTerminalClaim(Terminal);

            var result = await WithUnitOfWorkAsync(() => CreateSut().GetPaymentHistoryAsync(new GetPaymentHistoryInput()));

            result.Items.Select(i => i.Reference).ShouldBe(new[] { "NEWEST", "MIDDLE", "OLDEST" });
        }

        [Fact]
        public async Task Characterization_GetPaymentHistory_DynamicLinqSortExpression_SilentlyFallsBackToCreationTimeDesc()
        {
            await SeedThreeWithDistinctCreationTimesAsync();
            GiveCallerTerminalClaim(Terminal);

            // F-22: SortingSanitizer.IsSafe rejects anything with parentheses/operators, so the string
            // never reaches Dynamic LINQ. No exception, no oracle — just the default order.
            var result = await WithUnitOfWorkAsync(() => CreateSut().GetPaymentHistoryAsync(
                new GetPaymentHistoryInput { Sorting = "iif(TotalAmount>1000,0,1)" }));

            result.TotalCount.ShouldBe(3);
            result.Items.Select(i => i.Reference).ShouldBe(new[] { "NEWEST", "MIDDLE", "OLDEST" });
        }

        [Fact]
        public async Task Characterization_GetPaymentHistory_SyntacticallySafeButUnknownSortColumn_StillThrowsFromDynamicLinq()
        {
            await SeedThreeWithDistinctCreationTimesAsync();
            GiveCallerTerminalClaim(Terminal);

            // "NoSuchColumn desc" is a plain identifier path, so IsSafe returns TRUE and the string is
            // handed to System.Linq.Dynamic.Core, which cannot bind it. The COUNT query runs first and
            // succeeds; the throw comes from the list query.
            var ex = await Should.ThrowAsync<Exception>(
                () => WithUnitOfWorkAsync(() => CreateSut().GetPaymentHistoryAsync(
                    new GetPaymentHistoryInput { Sorting = "NoSuchColumn desc" })));

            ex.ShouldBeOfType<System.Linq.Dynamic.Core.Exceptions.ParseException>();
            ex.Message.ShouldContain("NoSuchColumn");
        }

        // -----------------------------------------------------------------------------------------
        // Filters — each one narrows WITHIN the terminal, never across it
        // -----------------------------------------------------------------------------------------

        [Fact]
        public async Task Characterization_GetPaymentHistory_StatusFilter_ComposesWithTheTerminalPredicate()
        {
            await SeedFilterFixtureAsync();
            GiveCallerTerminalClaim(Terminal);

            var result = await WithUnitOfWorkAsync(() => CreateSut().GetPaymentHistoryAsync(
                new GetPaymentHistoryInput { Status = PaymentStatus.Completed }));

            result.TotalCount.ShouldBe(2);
            result.Items.Select(i => i.Reference).OrderBy(r => r).ShouldBe(new[] { "F-LOW", "F-MID" });
            result.Items.ShouldAllBe(i => i.TerminalId == Terminal);
        }

        [Fact]
        public async Task Characterization_GetPaymentHistory_AmountBoundsAreInclusive()
        {
            await SeedFilterFixtureAsync();
            GiveCallerTerminalClaim(Terminal);

            var result = await WithUnitOfWorkAsync(() => CreateSut().GetPaymentHistoryAsync(
                new GetPaymentHistoryInput { MinAmount = 400m, MaxAmount = 1000m }));

            result.TotalCount.ShouldBe(1);
            result.Items.Single().Reference.ShouldBe("F-MID");
            result.Items.Single().TotalAmount.ShouldBe(500m);
        }

        [Fact]
        public async Task Characterization_GetPaymentHistory_FatouratiTransactionNumberIsASubstringMatchOnExternalRef()
        {
            await SeedFilterFixtureAsync();
            GiveCallerTerminalClaim(Terminal);

            var result = await WithUnitOfWorkAsync(() => CreateSut().GetPaymentHistoryAsync(
                new GetPaymentHistoryInput { FatouratiTransactionNumber = "BBB" }));

            result.TotalCount.ShouldBe(1);
            result.Items.Single().Reference.ShouldBe("F-MID");
            result.Items.Single().ExternalRef.ShouldBe("FAT-BBB-2");
        }

        [Fact]
        public async Task Characterization_GetPaymentHistory_PaymentMethodFilterIsExactEquality()
        {
            await SeedFilterFixtureAsync();
            GiveCallerTerminalClaim(Terminal);

            var result = await WithUnitOfWorkAsync(() => CreateSut().GetPaymentHistoryAsync(
                new GetPaymentHistoryInput { PaymentMethod = PaymentMethodCodes.CARD }));

            result.TotalCount.ShouldBe(1);
            result.Items.Single().Reference.ShouldBe("F-HIGH");
            result.Items.Single().PaymentMethod.ShouldBe("1");
        }

        [Fact]
        public async Task Characterization_GetPaymentHistory_DateRangeIsInclusiveOnCreationTime()
        {
            var middleCreationTime = await SeedFilterFixtureAsync();
            GiveCallerTerminalClaim(Terminal);

            var result = await WithUnitOfWorkAsync(() => CreateSut().GetPaymentHistoryAsync(
                new GetPaymentHistoryInput
                {
                    StartDate = middleCreationTime,
                    EndDate = middleCreationTime
                }));

            result.TotalCount.ShouldBe(1);
            result.Items.Single().Reference.ShouldBe("F-MID");
        }

        // -----------------------------------------------------------------------------------------
        // DTO projection
        // -----------------------------------------------------------------------------------------

        [Fact]
        public async Task Characterization_GetPaymentHistory_DtoCarriesTerminalIdTerminalRefAndPdvCodeButNotOperatorOrMerchantCode()
        {
            var id = Guid.NewGuid();
            await InsertPaymentAsync(NewPayment("R1", Terminal, id: id));
            GiveCallerTerminalClaim(Terminal);

            var result = await WithUnitOfWorkAsync(() => CreateSut().GetPaymentHistoryAsync(new GetPaymentHistoryInput()));

            var dto = result.Items.Single();
            dto.Id.ShouldBe(id);
            dto.TerminalId.ShouldBe(Terminal);
            dto.TerminalRef.ShouldBe("TERM001");
            dto.PdvCode.ShouldBe("PDV001");
            dto.Store.ShouldBe("STORE001");
            dto.CreancierId.ShouldBe("CRED001");

            // PaymentHistoryDto has no OperatorCode / MerchantCode / SerialNumber member at all, so those
            // three values are simply not observable through this endpoint — they must be asserted
            // against the Payment ENTITY instead (see PaymentTerminalColumnsCharacterizationTests).
            typeof(PaymentHistoryDto).GetProperty("OperatorCode").ShouldBeNull();
            typeof(PaymentHistoryDto).GetProperty("MerchantCode").ShouldBeNull();
            typeof(PaymentHistoryDto).GetProperty("SerialNumber").ShouldBeNull();

            var entity = await ReadPaymentAsync(id);
            entity.OperatorCode.ShouldBe("OP001");
            entity.MerchantCode.ShouldBe("MERCH001");
            entity.SerialNumber.ShouldBe("SN-1");
        }

        // -----------------------------------------------------------------------------------------
        // fixtures
        // -----------------------------------------------------------------------------------------

        private async Task SeedThreeWithDistinctCreationTimesAsync()
        {
            await InsertPaymentWithCreationTimeAsync(NewPayment("OLDEST", Terminal), new DateTime(2026, 1, 1, 8, 0, 0));
            await InsertPaymentWithCreationTimeAsync(NewPayment("MIDDLE", Terminal), new DateTime(2026, 1, 2, 8, 0, 0));
            await InsertPaymentWithCreationTimeAsync(NewPayment("NEWEST", Terminal), new DateTime(2026, 1, 3, 8, 0, 0));
        }

        /// <summary>Returns the CreationTime given to the middle (F-MID) row.</summary>
        private async Task<DateTime> SeedFilterFixtureAsync()
        {
            var middle = new DateTime(2026, 2, 2, 8, 0, 0);

            await InsertPaymentWithCreationTimeAsync(
                NewPayment("F-LOW", Terminal, PaymentStatus.Completed, 100m, PaymentMethodCodes.FATOURATI, "FAT-AAA-1"),
                new DateTime(2026, 2, 1, 8, 0, 0));
            await InsertPaymentWithCreationTimeAsync(
                NewPayment("F-MID", Terminal, PaymentStatus.Completed, 500m, PaymentMethodCodes.FATOURATI, "FAT-BBB-2"),
                middle);
            await InsertPaymentWithCreationTimeAsync(
                NewPayment("F-HIGH", Terminal, PaymentStatus.Failed, 5000m, PaymentMethodCodes.CARD, null),
                new DateTime(2026, 2, 3, 8, 0, 0));
            await InsertPaymentWithCreationTimeAsync(
                NewPayment("F-OTHER", OtherTerminal, PaymentStatus.Completed, 500m, PaymentMethodCodes.FATOURATI, "FAT-BBB-9"),
                middle);

            return middle;
        }

        private Task InsertPaymentWithCreationTimeAsync(Payment.Payments.Payment payment, DateTime creationTime)
        {
            // FullAuditedAggregateRoot stamps CreationTime on insert; overwrite it afterwards so the
            // ordering / date-range assertions are deterministic.
            payment.CreationTime = creationTime;
            return InsertPaymentAsync(payment);
        }
    }
}
