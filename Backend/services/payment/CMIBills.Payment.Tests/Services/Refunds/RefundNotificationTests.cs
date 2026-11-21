using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CMIBills.Payment.Entities.Refunds;
using CMIBills.Payment.Enums.Payments;
using CMIBills.Payment.Payments;
using CMIBills.Payment.Refunds;
using CMIBills.Payment.Services.Dtos.Notifications;
using CMIBills.Payment.Services.Dtos.Refunds;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Caching;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;
using Volo.Abp.Timing;
using Volo.Abp.Uow;
using Xunit;

namespace CMIBills.Payment.Tests.Services.Refunds
{
    /// <summary>
    /// POST /api/payment/refunds/notify - CMI has ALREADY executed the refund and is only notifying
    /// us. We record it and the payment follows the refund's REAL outcome.
    /// </summary>
    public class RefundNotificationTests
    {
        private const string FatouratiRef = "FT-TX-001";

        private readonly Mock<IRefundRepository> _refundRepository = new();
        private readonly Mock<IPaymentRepository> _paymentRepository = new();
        private readonly List<Refund> _inserted = new();

        private RefundsAppService CreateService()
        {
            _refundRepository
                .Setup(x => x.InsertAsync(It.IsAny<Refund>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((Refund r, bool _, CancellationToken __) =>
                {
                    _inserted.Add(r);
                    return r;
                });

            _refundRepository
                .Setup(x => x.UpdateAsync(It.IsAny<Refund>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((Refund r, bool _, CancellationToken __) => r);

            _paymentRepository
                .Setup(x => x.UpdateAsync(It.IsAny<Payment.Payments.Payment>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((Payment.Payments.Payment p, bool _, CancellationToken __) => p);

            var service = new RefundsAppService(
                _refundRepository.Object,
                new RefundManager(_refundRepository.Object),
                new Mock<IDistributedCache<RefundDownloadTokenCacheItem, string>>().Object,
                _paymentRepository.Object,
                CreateUnitOfWorkManager());

            service.LazyServiceProvider = CreateLazyServiceProvider();

            return service;
        }

        private static IAbpLazyServiceProvider CreateLazyServiceProvider()
        {
            // A fixed Kind=Local clock, which is what ABP's Clock returns in this service
            // (AbpClockOptions is not configured).
            var clock = new Mock<IClock>();
            clock.SetupGet(x => x.Now).Returns(new DateTime(2026, 7, 16, 14, 0, 0, DateTimeKind.Local));

            var services = new ServiceCollection();
            services.AddLogging();
            services.AddOptions();
            services.AddSingleton<IGuidGenerator>(SimpleGuidGenerator.Instance);
            services.AddSingleton(clock.Object);

            return new AbpLazyServiceProvider(services.BuildServiceProvider());
        }

        private static IUnitOfWorkManager CreateUnitOfWorkManager()
        {
            var uow = new Mock<IUnitOfWork>();
            uow.Setup(x => x.CompleteAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

            var manager = new Mock<IUnitOfWorkManager>();
            manager.Setup(x => x.Begin(It.IsAny<AbpUnitOfWorkOptions>(), It.IsAny<bool>())).Returns(uow.Object);

            return manager.Object;
        }

        private Payment.Payments.Payment GivenPayment(
            PaymentStatus status = PaymentStatus.Completed,
            decimal totalAmount = 100m,
            string? failureReason = null)
        {
            var payment = new Payment.Payments.Payment(
                id: Guid.NewGuid(),
                reference: "PAY-REF-1",
                totalAmount: totalAmount,
                externalRef: FatouratiRef,
                paymentStatus: status,
                failureReason: failureReason);

            _paymentRepository
                .Setup(x => x.FindByFatouratiTransactionRefAsync(FatouratiRef, It.IsAny<CancellationToken>()))
                .ReturnsAsync(payment);

            return payment;
        }

        private void GivenExistingRefund(Refund? refund)
        {
            _refundRepository
                .Setup(x => x.FindByFatouratiTransactionRefAsync(FatouratiRef, It.IsAny<CancellationToken>()))
                .ReturnsAsync(refund!);
        }

        private Refund AnExistingRefund(RefundStatus status)
        {
            return new Refund(
                Guid.NewGuid(),
                refundReference: "REF-EXISTING",
                fatouratiTransactionRef: FatouratiRef,
                paymentRef: "PAY-REF-1",
                refundedAmount: 100m,
                status: status,
                transactionDate: new DateTime(2026, 7, 16),
                isIntegrityVerified: true);
        }

        private static NotificationElementDto Notification(string statutTx, string? reason = null, decimal? amount = null, string? currency = null)
        {
            return new NotificationElementDto
            {
                FatouratiTransactionNumber = FatouratiRef,
                StatutTx = statutTx,
                Reason = reason,
                Amount = amount,
                Currency = currency
            };
        }

        #region statutTx -> RefundStatus + payment effect

        [Theory]
        [InlineData("SUCCESS")]
        [InlineData("COMPLETED")]
        [InlineData("success")]
        public async Task SuccessfulRefund_ShouldCompleteTheRefund_AndRefundThePayment(string statutTx)
        {
            var payment = GivenPayment(PaymentStatus.Completed);
            GivenExistingRefund(null);
            var service = CreateService();

            var result = await service.ProcessRefundNotificationAsync(Notification(statutTx));

            result.RefundStatus.ShouldBe(nameof(RefundStatus.Completed));
            result.PaymentStatus.ShouldBe(nameof(PaymentStatus.Refunded));
            payment.PaymentStatus.ShouldBe(PaymentStatus.Refunded);
            _inserted.ShouldHaveSingleItem().Status.ShouldBe(RefundStatus.Completed);
        }

        [Theory]
        [InlineData("PENDING", RefundStatus.Processing)]
        [InlineData("FAILED", RefundStatus.Failed)]
        [InlineData("REJECTED", RefundStatus.Rejected)]
        public async Task UnsuccessfulRefund_MustLeaveThePaymentStatusUntouched(string statutTx, RefundStatus expected)
        {
            // The original bug: the payment was set to Refunded unconditionally, even for a FAILED
            // or PENDING refund. Only a successful refund may refund the payment.
            var payment = GivenPayment(PaymentStatus.Completed);
            GivenExistingRefund(null);
            var service = CreateService();

            var result = await service.ProcessRefundNotificationAsync(Notification(statutTx));

            result.RefundStatus.ShouldBe(expected.ToString());
            result.PaymentStatus.ShouldBe(nameof(PaymentStatus.Completed));
            payment.PaymentStatus.ShouldBe(PaymentStatus.Completed);
            payment.PaymentStatus.ShouldNotBe(PaymentStatus.Refunded);
            _inserted.ShouldHaveSingleItem().Status.ShouldBe(expected);
        }

        [Theory]
        [InlineData(PaymentStatus.Autorized)]
        [InlineData(PaymentStatus.Pending)]
        [InlineData(PaymentStatus.Canceled)]
        public async Task FailedRefund_ShouldLeaveWhateverStatusThePaymentHad(PaymentStatus original)
        {
            var payment = GivenPayment(original);
            GivenExistingRefund(null);
            var service = CreateService();

            await service.ProcessRefundNotificationAsync(Notification("FAILED"));

            payment.PaymentStatus.ShouldBe(original);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("WHATEVER")]
        [InlineData("OK")]
        [InlineData("SUCCES")]
        public async Task UnknownStatus_ShouldBeRejected_NeverGuessed(string statutTx)
        {
            // The old code defaulted anything unrecognized to Processing. A status is never guessed
            // on a financial record.
            var payment = GivenPayment(PaymentStatus.Completed);
            GivenExistingRefund(null);
            var service = CreateService();

            var ex = await Should.ThrowAsync<BusinessException>(
                () => service.ProcessRefundNotificationAsync(Notification(statutTx)));

            ex.Code.ShouldBe(RefundDomainErrorCodes.StatutTxInvalid);
            _inserted.ShouldBeEmpty();
            payment.PaymentStatus.ShouldBe(PaymentStatus.Completed);
        }

        #endregion

        #region Guards

        [Fact]
        public async Task NoPaymentForTheFatouratiRef_ShouldThrowTransactionNotFound()
        {
            _paymentRepository
                .Setup(x => x.FindByFatouratiTransactionRefAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((Payment.Payments.Payment)null!);
            var service = CreateService();

            var ex = await Should.ThrowAsync<BusinessException>(
                () => service.ProcessRefundNotificationAsync(Notification("SUCCESS")));

            ex.Code.ShouldBe(RefundDomainErrorCodes.TransactionNotFound);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(100.01)]
        [InlineData(1000)]
        public async Task IncorrectAmount_ShouldBeRejected(decimal amount)
        {
            GivenPayment(PaymentStatus.Completed, totalAmount: 100m);
            GivenExistingRefund(null);
            var service = CreateService();

            var ex = await Should.ThrowAsync<BusinessException>(
                () => service.ProcessRefundNotificationAsync(Notification("SUCCESS", amount: amount)));

            ex.Code.ShouldBe(RefundDomainErrorCodes.AmountIncorrect);
            _inserted.ShouldBeEmpty();
        }

        [Fact]
        public async Task OmittedAmount_ShouldMeanTheFullPayment()
        {
            // "amount" is optional on the wire and a refund is all-or-nothing.
            GivenPayment(PaymentStatus.Completed, totalAmount: 250m);
            GivenExistingRefund(null);
            var service = CreateService();

            await service.ProcessRefundNotificationAsync(Notification("SUCCESS", amount: null));

            _inserted.ShouldHaveSingleItem().RefundedAmount.ShouldBe(250m);
        }

        [Fact]
        public async Task AmountEqualToTheTotal_ShouldBeAccepted()
        {
            GivenPayment(PaymentStatus.Completed, totalAmount: 100m);
            GivenExistingRefund(null);
            var service = CreateService();

            await service.ProcessRefundNotificationAsync(Notification("SUCCESS", amount: 100m));

            _inserted.ShouldHaveSingleItem().RefundedAmount.ShouldBe(100m);
        }

        #endregion

        #region reason -> FailureReason

        [Fact]
        public async Task Reason_ShouldBeAppendedToTheFailureReason()
        {
            var payment = GivenPayment(PaymentStatus.Completed);
            GivenExistingRefund(null);
            var service = CreateService();

            await service.ProcessRefundNotificationAsync(Notification("FAILED", reason: "insufficient funds"));

            payment.FailureReason.ShouldBe("insufficient funds");
        }

        [Fact]
        public async Task Reason_ShouldNotOverwriteExistingText()
        {
            var payment = GivenPayment(PaymentStatus.Completed, failureReason: "earlier note");
            GivenExistingRefund(null);
            var service = CreateService();

            await service.ProcessRefundNotificationAsync(Notification("REJECTED", reason: "refused by issuer"));

            payment.FailureReason.ShouldBe("earlier note | refused by issuer");
        }

        [Fact]
        public async Task Reason_ShouldBeAppendedEvenForASuccessfulRefund()
        {
            var payment = GivenPayment(PaymentStatus.Completed);
            GivenExistingRefund(null);
            var service = CreateService();

            await service.ProcessRefundNotificationAsync(Notification("SUCCESS", reason: "customer request"));

            payment.PaymentStatus.ShouldBe(PaymentStatus.Refunded);
            payment.FailureReason.ShouldBe("customer request");
        }

        #endregion

        #region Idempotency

        [Fact]
        public async Task ReplayingTheSameNotification_ShouldReturnTheExistingResult_WithoutADuplicateRow()
        {
            var existing = AnExistingRefund(RefundStatus.Completed);
            GivenPayment(PaymentStatus.Refunded);
            GivenExistingRefund(existing);
            var service = CreateService();

            var result = await service.ProcessRefundNotificationAsync(Notification("SUCCESS"));

            result.RefundReference.ShouldBe("REF-EXISTING");
            result.RefundStatus.ShouldBe(nameof(RefundStatus.Completed));
            _inserted.ShouldBeEmpty();
            _refundRepository.Verify(
                x => x.InsertAsync(It.IsAny<Refund>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Fact]
        public async Task ReplayingTheSameNotification_ShouldNotThrow()
        {
            GivenPayment(PaymentStatus.Refunded);
            GivenExistingRefund(AnExistingRefund(RefundStatus.Completed));
            var service = CreateService();

            await Should.NotThrowAsync(() => service.ProcessRefundNotificationAsync(Notification("SUCCESS")));
        }

        [Fact]
        public async Task ReplayingTheSameNotification_ShouldNotAppendTheReasonTwice()
        {
            var payment = GivenPayment(PaymentStatus.Refunded, failureReason: "customer request");
            GivenExistingRefund(AnExistingRefund(RefundStatus.Completed));
            var service = CreateService();

            await service.ProcessRefundNotificationAsync(Notification("SUCCESS", reason: "customer request"));

            payment.FailureReason.ShouldBe("customer request");
        }

        [Fact]
        public async Task ProgressionFromPendingToSuccess_ShouldUpdateInPlace_AndRefundThePayment()
        {
            var existing = AnExistingRefund(RefundStatus.Processing);
            var payment = GivenPayment(PaymentStatus.Completed);
            GivenExistingRefund(existing);
            var service = CreateService();

            var result = await service.ProcessRefundNotificationAsync(Notification("SUCCESS"));

            existing.Status.ShouldBe(RefundStatus.Completed);
            payment.PaymentStatus.ShouldBe(PaymentStatus.Refunded);
            result.RefundReference.ShouldBe("REF-EXISTING");
            _inserted.ShouldBeEmpty();
        }

        [Fact]
        public async Task ProgressionCarryingTheSameReason_ShouldNotDoubleAppendIt()
        {
            var payment = GivenPayment(PaymentStatus.Completed, failureReason: "pending at issuer");
            GivenExistingRefund(AnExistingRefund(RefundStatus.Processing));
            var service = CreateService();

            await service.ProcessRefundNotificationAsync(Notification("SUCCESS", reason: "pending at issuer"));

            payment.FailureReason.ShouldBe("pending at issuer");
        }

        [Theory]
        [InlineData("FAILED")]
        [InlineData("PENDING")]
        [InlineData("REJECTED")]
        public async Task AConflictingOutcomeOnAnAlreadyCompletedRefund_ShouldBeRefused(string statutTx)
        {
            // Money has already been returned; a notification cannot un-refund it.
            GivenPayment(PaymentStatus.Refunded);
            GivenExistingRefund(AnExistingRefund(RefundStatus.Completed));
            var service = CreateService();

            var ex = await Should.ThrowAsync<BusinessException>(
                () => service.ProcessRefundNotificationAsync(Notification(statutTx)));

            ex.Code.ShouldBe(RefundDomainErrorCodes.TransactionAlreadyRefunded);
        }

        #endregion

        #region Reconciliation set Refunded, then a real refund arrives (P7)

        [Fact]
        public async Task PaymentRefundedByReconciliation_ShouldStillRecordTheRealRefund()
        {
            // Reconciliation (statutTx REMBOURSEE) can set PaymentStatus.Refunded without ever
            // creating a Refund row. A status-based guard would then refuse the real refund
            // notification forever: the refund would exist in the world but never in our books.
            var payment = GivenPayment(PaymentStatus.Refunded);
            GivenExistingRefund(null);
            var service = CreateService();

            var result = await service.ProcessRefundNotificationAsync(Notification("SUCCESS"));

            _inserted.ShouldHaveSingleItem().FatouratiTransactionRef.ShouldBe(FatouratiRef);
            result.RefundStatus.ShouldBe(nameof(RefundStatus.Completed));
            result.PaymentStatus.ShouldBe(nameof(PaymentStatus.Refunded));
        }

        [Fact]
        public async Task PaymentRefundedByReconciliation_ShouldNotThrowAlreadyRefunded()
        {
            GivenPayment(PaymentStatus.Refunded);
            GivenExistingRefund(null);
            var service = CreateService();

            await Should.NotThrowAsync(() => service.ProcessRefundNotificationAsync(Notification("SUCCESS")));
        }

        #endregion

        #region Recorded refund content

        [Fact]
        public async Task TheRecordedRefund_ShouldCarryTheRemovedWireFieldsAsNull()
        {
            // channel/operator/source/split/tokenRef/orderId are gone from the frozen contract;
            // the entity keeps the columns and is simply passed null. (currency was re-added at
            // CMI's request - see CurrencyIsPersisted test below.)
            GivenPayment(PaymentStatus.Completed);
            GivenExistingRefund(null);
            var service = CreateService();

            await service.ProcessRefundNotificationAsync(Notification("SUCCESS"));

            var refund = _inserted.ShouldHaveSingleItem();
            refund.ChannelCode.ShouldBeNull();
            refund.OperatorCode.ShouldBeNull();
            refund.SourceId.ShouldBeNull();
            refund.TokenRef.ShouldBeNull();
            refund.OrderId.ShouldBeNull();
            refund.RefundSplit.ShouldBeNull();
        }

        [Fact]
        public async Task Currency_WhenSupplied_ShouldBePersistedOnTheRefund()
        {
            GivenPayment(PaymentStatus.Completed);
            GivenExistingRefund(null);
            var service = CreateService();

            await service.ProcessRefundNotificationAsync(Notification("SUCCESS", currency: "504"));

            _inserted.ShouldHaveSingleItem().Currency.ShouldBe("504");
        }

        [Fact]
        public async Task Currency_WhenOmitted_ShouldBeNullOnTheRefund()
        {
            GivenPayment(PaymentStatus.Completed);
            GivenExistingRefund(null);
            var service = CreateService();

            await service.ProcessRefundNotificationAsync(Notification("SUCCESS"));

            _inserted.ShouldHaveSingleItem().Currency.ShouldBeNull();
        }

        [Fact]
        public async Task TransactionDate_ShouldBeNormalizedToTheStorageFrame()
        {
            GivenPayment(PaymentStatus.Completed);
            GivenExistingRefund(null);
            var service = CreateService();

            var input = Notification("SUCCESS");
            input.TransactionDate = new DateTime(2026, 7, 16, 10, 0, 0, DateTimeKind.Utc);

            await service.ProcessRefundNotificationAsync(input);

            var refund = _inserted.ShouldHaveSingleItem();
            refund.TransactionDate.Kind.ShouldBe(DateTimeKind.Unspecified);
            refund.TransactionDate.ShouldBe(new DateTime(2026, 7, 16, 10, 0, 0));
        }

        [Fact]
        public async Task OmittedTransactionDate_ShouldFallBackToNow_WithoutThrowing()
        {
            GivenPayment(PaymentStatus.Completed);
            GivenExistingRefund(null);
            var service = CreateService();

            await service.ProcessRefundNotificationAsync(Notification("SUCCESS"));

            _inserted.ShouldHaveSingleItem().TransactionDate.ShouldNotBe(default);
        }

        #endregion
    }
}
