using System;
using CMIBills.Payment.Entities.Reconciliations;
using CMIBills.Payment.Enums.Payments;
using CMIBills.Payment.Enums.Reconciliations;
using CMIBills.Payment.Reconciliations;
using Shouldly;
using Xunit;

namespace CMIBills.Payment.Tests.Services.Reconciliations
{
    public class ReconciliationBatchTests
    {
        private static ReconciliationBatch NewBatch(int total)
        {
            return new ReconciliationBatch(Guid.NewGuid(), new DateTime(2026, 7, 16, 10, 0, 0), total);
        }

        private static ReconciliationBatch NewClaimedBatch(int total)
        {
            var batch = NewBatch(total);
            batch.TryClaimForProcessing(new DateTime(2026, 7, 16, 10, 0, 1));
            return batch;
        }

        #region Claim (exclusive Pending -> Processing)

        [Fact]
        public void NewBatch_ShouldStartPending()
        {
            NewBatch(10).State.ShouldBe(ReconciliationBatchState.Pending);
        }

        [Fact]
        public void Claim_ShouldSucceedOnce_AndSetStartedAt()
        {
            var batch = NewBatch(1);
            var startedAt = new DateTime(2026, 7, 16, 10, 0, 1);

            batch.TryClaimForProcessing(startedAt).ShouldBeTrue();

            batch.State.ShouldBe(ReconciliationBatchState.Processing);
            batch.StartedAt.ShouldBe(startedAt);
        }

        [Fact]
        public void Claim_ShouldBeExclusive_SecondWorkerLoses()
        {
            // The queue is at-least-once, so two workers can be handed the same batch. Only one may
            // walk the elements.
            var batch = NewBatch(1);
            batch.TryClaimForProcessing(DateTime.UtcNow).ShouldBeTrue();

            batch.TryClaimForProcessing(DateTime.UtcNow).ShouldBeFalse();
        }

        [Theory]
        [InlineData(ReconciliationBatchState.Completed)]
        [InlineData(ReconciliationBatchState.CompletedWithRejects)]
        public void Claim_ShouldRefuseAnAlreadyClosedBatch(ReconciliationBatchState closedState)
        {
            var batch = NewClaimedBatch(1);
            batch.MarkAsCompleted(1, closedState == ReconciliationBatchState.Completed ? 1 : 0, DateTime.UtcNow);
            batch.State.ShouldBe(closedState);

            batch.TryClaimForProcessing(DateTime.UtcNow).ShouldBeFalse();
        }

        #endregion

        #region Accounting - nothing may vanish

        [Fact]
        public void Completed_OnlyWhenEveryElementWasAccepted()
        {
            var batch = NewClaimedBatch(10);

            batch.MarkAsCompleted(processed: 10, accepted: 10, completedAt: DateTime.UtcNow);

            batch.State.ShouldBe(ReconciliationBatchState.Completed);
            batch.Rejected.ShouldBe(0);
        }

        [Fact]
        public void CompletedWithRejects_WhenSomeElementsWereRejected()
        {
            var batch = NewClaimedBatch(10);

            batch.MarkAsCompleted(processed: 10, accepted: 7, completedAt: DateTime.UtcNow);

            batch.State.ShouldBe(ReconciliationBatchState.CompletedWithRejects);
            batch.Rejected.ShouldBe(3);
        }

        [Fact]
        public void MustNotClaimCompleted_WhenAnElementNeverReachedAnOutcome()
        {
            // The dangerous case: an element threw AND recording its failure also threw, so it is
            // neither accepted nor rejected. CMI reads "Completed" as "the remise was applied", so
            // the batch must not say that while an instruction is unaccounted for.
            var batch = NewClaimedBatch(1000);

            batch.MarkAsCompleted(processed: 999, accepted: 999, completedAt: DateTime.UtcNow);

            batch.State.ShouldNotBe(ReconciliationBatchState.Completed);
            batch.State.ShouldBe(ReconciliationBatchState.CompletedWithRejects);
        }

        [Fact]
        public void AVanishedElement_ShouldSurfaceAsRejected_NotAsAGap()
        {
            var batch = NewClaimedBatch(1000);

            batch.MarkAsCompleted(processed: 999, accepted: 990, completedAt: DateTime.UtcNow);

            // Rejected is derived from Total, not from processed, so the one that never settled is
            // counted rather than hidden in the difference.
            batch.Rejected.ShouldBe(10);
            (batch.Accepted + batch.Rejected).ShouldBe(batch.Total);
        }

        [Theory]
        [InlineData(1000, 1000, 1000)]
        [InlineData(1000, 999, 990)]
        [InlineData(10, 5, 0)]
        [InlineData(1, 1, 1)]
        public void AcceptedPlusRejected_AlwaysEqualsTotal(int total, int processed, int accepted)
        {
            var batch = NewClaimedBatch(total);

            batch.MarkAsCompleted(processed, accepted, DateTime.UtcNow);

            (batch.Accepted + batch.Rejected).ShouldBe(total);
        }

        [Fact]
        public void NothingProcessedAtAll_ShouldBeFailed_NotAPartialSuccess()
        {
            var batch = NewClaimedBatch(10);

            batch.MarkAsCompleted(processed: 0, accepted: 0, completedAt: DateTime.UtcNow);

            batch.State.ShouldBe(ReconciliationBatchState.Failed);
            batch.Rejected.ShouldBe(10);
        }

        [Fact]
        public void MarkAsFailed_ShouldStillAccountForEveryElement()
        {
            var batch = NewClaimedBatch(10);

            batch.MarkAsFailed(processed: 3, accepted: 2, completedAt: DateTime.UtcNow);

            batch.State.ShouldBe(ReconciliationBatchState.Failed);
            (batch.Accepted + batch.Rejected).ShouldBe(10);
        }

        [Fact]
        public void Closing_ShouldRecomputeCounters_SoARerunCannotDoubleCount()
        {
            var batch = NewClaimedBatch(10);

            batch.MarkAsCompleted(10, 6, DateTime.UtcNow);
            batch.MarkAsCompleted(10, 6, DateTime.UtcNow);

            batch.Accepted.ShouldBe(6);
            batch.Rejected.ShouldBe(4);
        }

        #endregion
    }

    public class ReconciliationItemTests
    {
        private static ReconciliationItem NewItem()
        {
            return new ReconciliationItem(Guid.NewGuid(), Guid.NewGuid(), "TX-1", "REGLEE");
        }

        [Fact]
        public void NewItem_ShouldBeUnsettled()
        {
            var item = NewItem();

            item.ProcessedAt.ShouldBeNull();
            item.Accepted.ShouldBeFalse();
            item.Attempts.ShouldBe(0);
        }

        [Fact]
        public void MarkAccepted_ShouldRecordBothStatusesAndSettle()
        {
            var item = NewItem();

            item.MarkAccepted(PaymentStatus.Autorized, PaymentStatus.Completed, new DateTime(2026, 7, 16));

            item.Accepted.ShouldBeTrue();
            item.PreviousStatus.ShouldBe(PaymentStatus.Autorized);
            item.NewStatus.ShouldBe(PaymentStatus.Completed);
            item.ErrorMessage.ShouldBeNull();
            item.ProcessedAt.ShouldNotBeNull();
        }

        [Fact]
        public void MarkRejected_ShouldSettleWithoutANewStatus()
        {
            var item = NewItem();

            item.MarkRejected("no such payment", new DateTime(2026, 7, 16));

            item.Accepted.ShouldBeFalse();
            item.NewStatus.ShouldBeNull();
            item.ErrorMessage.ShouldBe("no such payment");
            item.ProcessedAt.ShouldNotBeNull();
        }

        #region Transient vs permanent

        [Fact]
        public void TransientFailure_ShouldStayRetryable_NotDiscardTheInstruction()
        {
            // A lost concurrency race must not permanently discard a reconciliation instruction,
            // nor be reported to CMI as a rejection.
            var item = NewItem();

            var isFinal = item.RecordFailedAttempt("conflict", isTransient: true, maxAttempts: 3, now: DateTime.UtcNow);

            isFinal.ShouldBeFalse();
            item.ProcessedAt.ShouldBeNull();
            item.Attempts.ShouldBe(1);
        }

        [Fact]
        public void PermanentFailure_ShouldSettleImmediately()
        {
            var item = NewItem();

            var isFinal = item.RecordFailedAttempt("bad data", isTransient: false, maxAttempts: 3, now: DateTime.UtcNow);

            isFinal.ShouldBeTrue();
            item.ProcessedAt.ShouldNotBeNull();
            item.Accepted.ShouldBeFalse();
        }

        [Fact]
        public void TransientFailure_ShouldBeGivenUpOnAtTheAttemptCap()
        {
            // A poison element must not loop forever.
            var item = NewItem();

            item.RecordFailedAttempt("conflict", true, 3, DateTime.UtcNow).ShouldBeFalse();
            item.RecordFailedAttempt("conflict", true, 3, DateTime.UtcNow).ShouldBeFalse();
            item.RecordFailedAttempt("conflict", true, 3, DateTime.UtcNow).ShouldBeTrue();

            item.Attempts.ShouldBe(3);
            item.ProcessedAt.ShouldNotBeNull();
            item.Accepted.ShouldBeFalse();
        }

        [Fact]
        public void WouldExhaustAttempts_ShouldPredictTheLastAttempt()
        {
            var item = NewItem();

            item.WouldExhaustAttempts(3).ShouldBeFalse();
            item.RecordFailedAttempt("x", true, 3, DateTime.UtcNow);
            item.WouldExhaustAttempts(3).ShouldBeFalse();
            item.RecordFailedAttempt("x", true, 3, DateTime.UtcNow);
            item.WouldExhaustAttempts(3).ShouldBeTrue();
        }

        [Fact]
        public void ErrorMessage_ShouldBeTruncated_NotThrow_OnTheRejectionPath()
        {
            var item = NewItem();

            Should.NotThrow(() => item.MarkRejected(new string('x', 5000), DateTime.UtcNow));

            item.ErrorMessage!.Length.ShouldBe(ReconciliationConsts.ErrorMessageMaxLength);
        }

        #endregion

        [Fact]
        public void BlankButPresentKey_ShouldBeAccepted_AndRejectedPerElementLater()
        {
            // An inbox record keeps verbatim what CMI submitted. A blank key is not a structural
            // defect: it simply never matches a payment and is rejected per element, rather than
            // throwing and taking the whole remise down with a 500.
            Should.NotThrow(() => new ReconciliationItem(Guid.NewGuid(), Guid.NewGuid(), "   ", "   "));
        }

        [Fact]
        public void NullKey_ShouldStillBeRefused()
        {
            Should.Throw<ArgumentException>(() =>
                new ReconciliationItem(Guid.NewGuid(), Guid.NewGuid(), null!, "REGLEE"));
        }
    }
}
