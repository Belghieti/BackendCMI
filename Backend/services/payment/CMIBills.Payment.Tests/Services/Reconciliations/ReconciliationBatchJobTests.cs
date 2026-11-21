using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CMIBills.Payment.BackgroundJobs.Reconciliations;
using CMIBills.Payment.Data.Reconciliations;
using CMIBills.Payment.Entities.Reconciliations;
using CMIBills.Payment.Enums.Payments;
using CMIBills.Payment.Enums.Reconciliations;
using CMIBills.Payment.Localization;
using CMIBills.Payment.Payments;
using CMIBills.Payment.Reconciliations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Moq;
using Shouldly;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Volo.Abp.Uow;
using Xunit;

namespace CMIBills.Payment.Tests.Services.Reconciliations
{
    /// <summary>
    /// The background job that applies a CMI remise. The properties that matter here are that one
    /// element can never take the batch down, and that nothing is silently dropped.
    /// </summary>
    public class ReconciliationBatchJobTests
    {
        private readonly Mock<IReconciliationBatchRepository> _batchRepository = new();
        private readonly Mock<IReconciliationItemRepository> _itemRepository = new();
        private readonly Mock<IPaymentRepository> _paymentRepository = new();
        private readonly Mock<IUnitOfWorkManager> _uowManager = new();

        private readonly List<ReconciliationItem> _items = new();
        private readonly Dictionary<string, Payment.Payments.Payment> _payments = new();

        private ReconciliationBatch _batch = null!;
        private int _beginCallCount;
        private readonly List<bool> _beginRequiresNew = new();

        /// <summary>
        /// Default behaviour is registered once, up front, so that a test can override a specific
        /// call afterwards (Moq honours the last matching setup).
        /// </summary>
        public ReconciliationBatchJobTests()
        {
            // Batch
            _batchRepository
                .Setup(x => x.FindAsync(It.IsAny<Guid>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(() => _batch);
            _batchRepository
                .Setup(x => x.UpdateAsync(It.IsAny<ReconciliationBatch>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ReconciliationBatch b, bool _, CancellationToken __) => b);

            // Items
            _itemRepository
                .Setup(x => x.GetIdsByBatchAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(() => _items.Select(i => i.Id).ToList());
            _itemRepository
                .Setup(x => x.GetRetryableIdsByBatchAsync(It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((Guid _, int max, CancellationToken __) =>
                    _items.Where(i => i.ProcessedAt == null && i.Attempts < max).Select(i => i.Id).ToList());
            _itemRepository
                .Setup(x => x.FindAsync(It.IsAny<Guid>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((Guid id, bool _, CancellationToken __) => _items.FirstOrDefault(i => i.Id == id)!);
            _itemRepository
                .Setup(x => x.UpdateAsync(It.IsAny<ReconciliationItem>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ReconciliationItem i, bool _, CancellationToken __) => i);
            _itemRepository
                .Setup(x => x.GetOutcomeCountsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(() => (
                    _items.Count(i => i.ProcessedAt != null),
                    _items.Count(i => i.ProcessedAt != null && i.Accepted)));

            // Payments
            _paymentRepository
                .Setup(x => x.FindByFatouratiTransactionRefAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((string reference, CancellationToken _) =>
                    _payments.TryGetValue(reference, out var p) ? p : null!);
            _paymentRepository
                .Setup(x => x.UpdateAsync(It.IsAny<Payment.Payments.Payment>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((Payment.Payments.Payment p, bool _, CancellationToken __) => p);

            // Unit of work: record every Begin so the isolation can be asserted.
            var uow = new Mock<IUnitOfWork>();
            uow.Setup(x => x.CompleteAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
            _uowManager
                .Setup(x => x.Begin(It.IsAny<AbpUnitOfWorkOptions>(), It.IsAny<bool>()))
                .Returns((AbpUnitOfWorkOptions _, bool requiresNew) =>
                {
                    _beginCallCount++;
                    _beginRequiresNew.Add(requiresNew);
                    return uow.Object;
                });
        }

        private ReconciliationBatchJob CreateJob()
        {
            var currentTenant = new Mock<ICurrentTenant>();
            currentTenant.Setup(x => x.Change(It.IsAny<Guid?>(), It.IsAny<string>())).Returns(Mock.Of<IDisposable>());

            var clock = new Mock<IClock>();
            clock.SetupGet(x => x.Now).Returns(new DateTime(2026, 7, 16, 14, 0, 0, DateTimeKind.Local));

            var localizer = new Mock<IStringLocalizer<PaymentResource>>();
            localizer.Setup(x => x[It.IsAny<string>()])
                .Returns((string name) => new LocalizedString(name, name));
            localizer.Setup(x => x[It.IsAny<string>(), It.IsAny<object[]>()])
                .Returns((string name, object[] _) => new LocalizedString(name, name));

            return new ReconciliationBatchJob(
                _batchRepository.Object,
                _itemRepository.Object,
                _paymentRepository.Object,
                _uowManager.Object,
                currentTenant.Object,
                clock.Object,
                localizer.Object);
        }

        private void GivenBatch(int total) =>
            _batch = new ReconciliationBatch(Guid.NewGuid(), new DateTime(2026, 7, 16), total);

        private Payment.Payments.Payment GivenPayment(string fatouratiRef, PaymentStatus status)
        {
            var payment = new Payment.Payments.Payment(
                id: Guid.NewGuid(),
                reference: $"PAY-{fatouratiRef}",
                totalAmount: 100m,
                externalRef: fatouratiRef,
                paymentStatus: status);

            _payments[fatouratiRef] = payment;
            return payment;
        }

        private ReconciliationItem GivenItem(string fatouratiRef, string statutTx, string? reason = null)
        {
            var item = new ReconciliationItem(
                Guid.NewGuid(), _batch.Id, fatouratiRef, statutTx, reason);
            _items.Add(item);
            return item;
        }

        private Task RunAsync() =>
            CreateJob().ExecuteAsync(new ReconciliationBatchJobArgs { BatchId = _batch.Id, TenantId = null });

        #region statutTx -> PaymentStatus

        [Theory]
        [InlineData("REGLEE", PaymentStatus.Completed)]
        [InlineData("AUTORISEE", PaymentStatus.Autorized)]
        [InlineData("ANNULEE", PaymentStatus.Canceled)]
        [InlineData("REMBOURSEE", PaymentStatus.Refunded)]
        [InlineData("REJETEE", PaymentStatus.Rejected)]
        public async Task ShouldApplyTheMappedStatusToThePayment(string statutTx, PaymentStatus expected)
        {
            GivenBatch(1);
            var payment = GivenPayment("TX-1", PaymentStatus.Autorized);
            GivenItem("TX-1", statutTx);

            await RunAsync();

            payment.PaymentStatus.ShouldBe(expected);
            _items[0].Accepted.ShouldBeTrue();
            _items[0].NewStatus.ShouldBe(expected);
            _batch.State.ShouldBe(ReconciliationBatchState.Completed);
        }

        [Fact]
        public async Task ShouldRecordThePreviousStatus()
        {
            GivenBatch(1);
            GivenPayment("TX-1", PaymentStatus.Autorized);
            GivenItem("TX-1", "REGLEE");

            await RunAsync();

            _items[0].PreviousStatus.ShouldBe(PaymentStatus.Autorized);
            _items[0].NewStatus.ShouldBe(PaymentStatus.Completed);
        }

        [Fact]
        public async Task ReconciliationIsAuthoritative_AndMayOverwriteAnyStatus()
        {
            // Last write wins, by client decision: reconciliation may move a payment to any status,
            // including away from Refunded.
            GivenBatch(1);
            var payment = GivenPayment("TX-1", PaymentStatus.Refunded);
            GivenItem("TX-1", "REGLEE");

            await RunAsync();

            payment.PaymentStatus.ShouldBe(PaymentStatus.Completed);
        }

        [Fact]
        public async Task Reason_ShouldBeAppendedToThePayment()
        {
            GivenBatch(1);
            var payment = GivenPayment("TX-1", PaymentStatus.Autorized);
            GivenItem("TX-1", "REJETEE", reason: "rejected by creditor");

            await RunAsync();

            payment.FailureReason.ShouldBe("rejected by creditor");
        }

        #endregion

        #region A bad element must never take the batch down

        [Fact]
        public async Task UnknownStatus_ShouldRejectTheElement_WithoutAbortingTheBatch()
        {
            GivenBatch(3);
            var p1 = GivenPayment("TX-1", PaymentStatus.Autorized);
            var p3 = GivenPayment("TX-3", PaymentStatus.Autorized);
            GivenItem("TX-1", "REGLEE");
            GivenItem("TX-2", "WHO_KNOWS");
            GivenItem("TX-3", "REGLEE");

            await RunAsync();

            // The unknown one is rejected...
            _items[1].Accepted.ShouldBeFalse();
            _items[1].ProcessedAt.ShouldNotBeNull();
            _items[1].NewStatus.ShouldBeNull();

            // ...and its neighbours are applied regardless.
            p1.PaymentStatus.ShouldBe(PaymentStatus.Completed);
            p3.PaymentStatus.ShouldBe(PaymentStatus.Completed);

            _batch.State.ShouldBe(ReconciliationBatchState.CompletedWithRejects);
            _batch.Accepted.ShouldBe(2);
            _batch.Rejected.ShouldBe(1);
        }

        [Fact]
        public async Task PaymentNotFound_ShouldRejectTheElement_WithoutAbortingTheBatch()
        {
            GivenBatch(2);
            var p1 = GivenPayment("TX-1", PaymentStatus.Autorized);
            GivenItem("TX-1", "REGLEE");
            GivenItem("TX-MISSING", "REGLEE");

            await RunAsync();

            p1.PaymentStatus.ShouldBe(PaymentStatus.Completed);
            _items[1].Accepted.ShouldBeFalse();
            _items[1].ErrorMessage.ShouldNotBeNull();
            _batch.State.ShouldBe(ReconciliationBatchState.CompletedWithRejects);
        }

        [Fact]
        public async Task AnElementThatThrows_ShouldNotStopTheOnesAfterIt()
        {
            // The isolation property: one element's failure is its own.
            GivenBatch(3);
            var p1 = GivenPayment("TX-1", PaymentStatus.Autorized);
            var p2 = GivenPayment("TX-2", PaymentStatus.Autorized);
            var p3 = GivenPayment("TX-3", PaymentStatus.Autorized);
            GivenItem("TX-1", "REGLEE");
            GivenItem("TX-2", "REGLEE");
            GivenItem("TX-3", "REGLEE");

            // The middle element blows up on write, permanently.
            _paymentRepository
                .Setup(x => x.UpdateAsync(p2, It.IsAny<bool>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InvalidOperationException("boom"));

            await RunAsync();

            p1.PaymentStatus.ShouldBe(PaymentStatus.Completed);
            p3.PaymentStatus.ShouldBe(PaymentStatus.Completed);
            _items[0].Accepted.ShouldBeTrue();
            _items[2].Accepted.ShouldBeTrue();
            _items[1].Accepted.ShouldBeFalse();

            _batch.State.ShouldBe(ReconciliationBatchState.CompletedWithRejects);
            (_batch.Accepted + _batch.Rejected).ShouldBe(_batch.Total);
        }

        [Fact]
        public async Task EveryElementShouldGetItsOwnRequiresNewUnitOfWork()
        {
            // This is what makes one element's rollback its own: a shared unit of work would take
            // the whole batch down with the first failure.
            GivenBatch(3);
            GivenPayment("TX-1", PaymentStatus.Autorized);
            GivenPayment("TX-2", PaymentStatus.Autorized);
            GivenPayment("TX-3", PaymentStatus.Autorized);
            GivenItem("TX-1", "REGLEE");
            GivenItem("TX-2", "REGLEE");
            GivenItem("TX-3", "REGLEE");

            await RunAsync();

            // claim + list ids + 3 elements + retry sweep + close
            _beginCallCount.ShouldBeGreaterThanOrEqualTo(3 + 3);
            _beginRequiresNew.ShouldAllBe(requiresNew => requiresNew);
        }

        #endregion

        #region Transient vs permanent

        private sealed class FakeTransientDbException : DbException
        {
            public override string SqlState => "40001"; // serialization_failure
        }

        [Fact]
        public async Task ATransientFailure_ShouldBeRetried_AndCanSucceedOnTheRetry()
        {
            GivenBatch(1);
            var payment = GivenPayment("TX-1", PaymentStatus.Autorized);
            GivenItem("TX-1", "REGLEE");

            var attempts = 0;
            _paymentRepository
                .Setup(x => x.UpdateAsync(payment, It.IsAny<bool>(), It.IsAny<CancellationToken>()))
                .Returns((Payment.Payments.Payment p, bool _, CancellationToken __) =>
                {
                    attempts++;
                    if (attempts == 1)
                    {
                        throw new FakeTransientDbException();
                    }

                    return Task.FromResult(p);
                });

            await RunAsync();

            // A 50ms lock conflict must not permanently discard a reconciliation instruction.
            attempts.ShouldBe(2);
            _items[0].Accepted.ShouldBeTrue();
            _batch.State.ShouldBe(ReconciliationBatchState.Completed);
        }

        [Fact]
        public async Task ATransientFailureThatNeverClears_ShouldBeGivenUpOnAtTheCap()
        {
            GivenBatch(1);
            var payment = GivenPayment("TX-1", PaymentStatus.Autorized);
            GivenItem("TX-1", "REGLEE");

            _paymentRepository
                .Setup(x => x.UpdateAsync(payment, It.IsAny<bool>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new FakeTransientDbException());

            await RunAsync();

            // Bounded: a poison element cannot loop forever.
            _items[0].Attempts.ShouldBe(ReconciliationConsts.MaxItemAttempts);
            _items[0].ProcessedAt.ShouldNotBeNull();
            _items[0].Accepted.ShouldBeFalse();
            _batch.State.ShouldBe(ReconciliationBatchState.CompletedWithRejects);
        }

        [Fact]
        public async Task APermanentFailure_ShouldBeRejectedImmediately_WithoutRetrying()
        {
            GivenBatch(1);
            var payment = GivenPayment("TX-1", PaymentStatus.Autorized);
            GivenItem("TX-1", "REGLEE");

            var attempts = 0;
            _paymentRepository
                .Setup(x => x.UpdateAsync(payment, It.IsAny<bool>(), It.IsAny<CancellationToken>()))
                .Returns(() =>
                {
                    attempts++;
                    throw new InvalidOperationException("this will never work");
                });

            await RunAsync();

            attempts.ShouldBe(1);
            _items[0].Attempts.ShouldBe(1);
            _items[0].ProcessedAt.ShouldNotBeNull();
            _items[0].Accepted.ShouldBeFalse();
        }

        #endregion

        #region Batch lifecycle

        [Fact]
        public async Task ShouldClaimThePendingBatchAndCloseIt()
        {
            GivenBatch(1);
            GivenPayment("TX-1", PaymentStatus.Autorized);
            GivenItem("TX-1", "REGLEE");

            await RunAsync();

            _batch.StartedAt.ShouldNotBeNull();
            _batch.CompletedAt.ShouldNotBeNull();
            _batch.State.ShouldBe(ReconciliationBatchState.Completed);
        }

        [Fact]
        public async Task AnAlreadyClaimedBatch_ShouldBeLeftAlone()
        {
            // At-least-once delivery: another worker already owns it.
            GivenBatch(1);
            _batch.TryClaimForProcessing(new DateTime(2026, 7, 16, 9, 0, 0));
            var payment = GivenPayment("TX-1", PaymentStatus.Autorized);
            GivenItem("TX-1", "REGLEE");

            await RunAsync();

            payment.PaymentStatus.ShouldBe(PaymentStatus.Autorized);
            _items[0].ProcessedAt.ShouldBeNull();
            _batch.State.ShouldBe(ReconciliationBatchState.Processing);
        }

        [Fact]
        public async Task AnAlreadyClosedBatch_ShouldNotBeReprocessed()
        {
            GivenBatch(1);
            _batch.TryClaimForProcessing(DateTime.UtcNow);
            _batch.MarkAsCompleted(1, 1, DateTime.UtcNow);
            var payment = GivenPayment("TX-1", PaymentStatus.Autorized);
            GivenItem("TX-1", "REGLEE");

            await RunAsync();

            payment.PaymentStatus.ShouldBe(PaymentStatus.Autorized);
        }

        [Fact]
        public async Task AnAlreadySettledElement_ShouldNotBeAppliedTwice()
        {
            GivenBatch(1);
            var payment = GivenPayment("TX-1", PaymentStatus.Autorized);
            var item = GivenItem("TX-1", "REGLEE");
            item.MarkAccepted(PaymentStatus.Pending, PaymentStatus.Completed, new DateTime(2026, 7, 15));

            await RunAsync();

            // Untouched: the element was already settled on a previous run.
            payment.PaymentStatus.ShouldBe(PaymentStatus.Autorized);
            item.Attempts.ShouldBe(1);
        }

        [Fact]
        public async Task AMissingBatch_ShouldNotThrow()
        {
            GivenBatch(0);
            var batchId = _batch.Id;
            _batch = null!;

            var job = CreateJob();

            await Should.NotThrowAsync(() =>
                job.ExecuteAsync(new ReconciliationBatchJobArgs { BatchId = batchId, TenantId = null }));
        }

        #endregion
    }
}
