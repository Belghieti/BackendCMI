using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CMIBills.Payment.BackgroundJobs;
using CMIBills.Payment.Entities.Payments;
using CMIBills.Payment.Enums.Payments;
using CMIBills.Payment.Payments;
using CMIBills.Payment.Services.Dtos.Grpc.Pdv;
using CMIBills.Payment.Services.Dtos.HttpCommunications.FatouratiStatus;
using CMIBills.Payment.Services.Dtos.Payments;
using CMIBills.Payment.Services.Dtos.TimeoutConfigs;
using CMIBills.Payment.Services.FatouratiApiClients;
using CMIBills.Payment.Services.PaymentProcessing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;
using Shouldly;
using Volo.Abp.BackgroundJobs;
using Volo.Abp.Uow;
using Xunit;

namespace CMIBills.Payment.Tests.Services.Payments
{
    /// <summary>
    /// Guards the async status-consultation persistence bug: the async path
    /// (<see cref="PaymentStatusHandler"/>, driven by <c>PaymentStatusConsultationJob</c>) must
    /// actually COMMIT the resolved status, not merely mutate the entity in memory.
    ///
    /// An ABP background job runs with NO ambient committing unit of work (the RabbitMQ job queue and
    /// <c>BackgroundJobExecuter</c> open none, and <c>AsyncBackgroundJob&lt;T&gt;</c> is not
    /// <c>IUnitOfWorkEnabled</c>). So <c>UpdateAsync(payment)</c> alone only marks the row dirty and
    /// SaveChanges never fires — the status change is silently lost. These tests assert the write is
    /// committed by verifying an explicit unit of work is opened AND completed around every mutation.
    ///
    /// PRE-FIX these tests FAIL: the old handler had no <see cref="IUnitOfWorkManager"/> and never
    /// called <c>Begin</c>/<c>CompleteAsync</c>, so the CompleteAsync verification fails (nothing is
    /// ever committed). POST-FIX they pass. NOTE: an integration test asserting real DB persistence
    /// would NOT catch this — the test host forces <c>AddAlwaysDisableUnitOfWorkTransaction</c>, which
    /// makes even the buggy pattern persist. The defect only surfaces at the UoW-commit contract level.
    /// </summary>
    public class PaymentStatusHandlerPersistenceTests
    {
        private readonly Mock<IPaymentRepository> _repo = new();
        private readonly Mock<IFatouratiApiClient> _fatourati = new();
        private readonly Mock<IBackgroundJobManager> _jobs = new();
        private readonly Mock<IPaymentOperationExecutor> _executor = new();
        private readonly Mock<IUnitOfWorkManager> _uowManager = new();
        private readonly Mock<IUnitOfWork> _uow = new();

        private int _beginCount;
        private int _completeCount;
        private readonly List<bool> _beginRequiresNew = new();
        private readonly List<bool?> _beginIsTransactional = new();

        public PaymentStatusHandlerPersistenceTests()
        {
            _repo
                .Setup(x => x.UpdateAsync(It.IsAny<Payment.Payments.Payment>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((Payment.Payments.Payment p, bool _, CancellationToken __) => p);

            _uow
                .Setup(x => x.CompleteAsync(It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask)
                .Callback(() => _completeCount++);

            _uowManager
                .Setup(x => x.Begin(It.IsAny<AbpUnitOfWorkOptions>(), It.IsAny<bool>()))
                .Returns((AbpUnitOfWorkOptions options, bool requiresNew) =>
                {
                    _beginCount++;
                    _beginRequiresNew.Add(requiresNew);
                    _beginIsTransactional.Add(options.IsTransactional);
                    return _uow.Object;
                });
        }

        private PaymentStatusHandler CreateHandler() => new(
            _repo.Object,
            _fatourati.Object,
            _jobs.Object,
            new Mock<IConfiguration>().Object,
            new Mock<ILogger<PaymentStatusHandler>>().Object,
            _executor.Object,
            _uowManager.Object);

        private static Payment.Payments.Payment CreatePayment(string method) =>
            new(
                id: Guid.NewGuid(),
                reference: "REF-" + Guid.NewGuid(),
                totalAmount: 1000m,
                externalRef: "EXT-" + Guid.NewGuid(),
                paymentStatus: PaymentStatus.Pending,
                currency: "504",
                paymentMethod: method,
                paymentMode: PaymentModeCodes.TPE_PUSH,
                pdvCode: "PDV001",
                terminalId: Guid.NewGuid(),
                terminalRef: "TERM001",
                operatorCode: "OP001",
                creancierId: "CRED001",
                creanceId: "CREANCE001",
                store: "STORE001",
                merchantCode: "MERCH001",
                refTxSysPmt: "P-AUTH-1");

        private static PaymentStatusConsultationJobArgs Args(
            Payment.Payments.Payment payment,
            string paymentMethod,
            bool creditorAllowsAnnulation = false,
            bool creditorAllowsRetry = false) => new()
            {
                PaymentId = payment.Id,
                PaymentRef = payment.Reference,
                FatouratiTxRef = payment.ExternalRef,
                CurrentStep = 1,
                MaxSteps = 5,
                StepDelaysSeconds = new List<int> { 0, 60, 180, 600, 3600, 7200 },
                TimeoutConfig = new TimeoutConfigDto { AsyncEnabled = true, AsyncStepDelaysJson = "[0, 60, 180]" },
                PaymentMethod = paymentMethod,
                Pdv = new PdvCompleteInfo { ActorId = Guid.NewGuid(), ActorCode = "PDV001" },
                OriginalInput = new UpdatePaymentStatusDto { PaymentRef = payment.Reference },
                CreditorAllowsAnnulation = creditorAllowsAnnulation,
                CreditorAllowsRetry = creditorAllowsRetry
            };

        private static TransactionStatusResponseDto StatusResponse(string statut) =>
            new() { Statut = statut, CodeReconciliation = "REC", RefReglement = "REF" };

        // ---- REGLEE -> Completed, committed --------------------------------------------------------

        [Fact]
        public async Task Reglee_ShouldMarkCompleted_AndCommitTheWrite()
        {
            var payment = CreatePayment(PaymentMethodCodes.FATOURATI);
            var handler = CreateHandler();

            var shouldContinue = await handler.HandleStatusResponseAsync(
                payment, StatusResponse(TransactionStatus.REGLEE), Args(payment, PaymentMethodCodes.FATOURATI));

            shouldContinue.ShouldBeFalse();
            payment.PaymentStatus.ShouldBe(PaymentStatus.Completed);
            // The bug: without an opened+completed unit of work the write never reaches the DB.
            _beginCount.ShouldBeGreaterThanOrEqualTo(1);
            _completeCount.ShouldBeGreaterThanOrEqualTo(1);
            _repo.Verify(x => x.UpdateAsync(payment, It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.AtLeastOnce);
        }

        // ---- ANNULEE -> Canceled / Rejected, committed --------------------------------------------

        [Fact]
        public async Task Annulee_CreditorAllowsAnnulation_ShouldMarkCanceled_AndCommit()
        {
            var payment = CreatePayment(PaymentMethodCodes.FATOURATI);
            var handler = CreateHandler();

            var shouldContinue = await handler.HandleStatusResponseAsync(
                payment,
                StatusResponse(TransactionStatus.ANNULEE),
                Args(payment, PaymentMethodCodes.FATOURATI, creditorAllowsAnnulation: true));

            shouldContinue.ShouldBeFalse();
            payment.PaymentStatus.ShouldBe(PaymentStatus.Canceled);
            _completeCount.ShouldBeGreaterThanOrEqualTo(1);
        }

        [Fact]
        public async Task Annulee_CreditorDoesNotAllowAnnulation_ShouldMarkRejected_AndCommit()
        {
            var payment = CreatePayment(PaymentMethodCodes.FATOURATI);
            var handler = CreateHandler();

            var shouldContinue = await handler.HandleStatusResponseAsync(
                payment,
                StatusResponse(TransactionStatus.ANNULEE),
                Args(payment, PaymentMethodCodes.FATOURATI, creditorAllowsAnnulation: false));

            shouldContinue.ShouldBeFalse();
            payment.PaymentStatus.ShouldBe(PaymentStatus.Rejected);
            _completeCount.ShouldBeGreaterThanOrEqualTo(1);
        }

        // ---- AUTORISEE -> Autorized, committed ----------------------------------------------------

        [Fact]
        public async Task Autorisee_Card_ShouldMarkAutorized_AndCommit_AndContinue()
        {
            // The exact production symptom: async sees AUTORISEE but the DB row stayed Pending.
            var payment = CreatePayment(PaymentMethodCodes.CARD);
            var handler = CreateHandler();

            var shouldContinue = await handler.HandleStatusResponseAsync(
                payment, StatusResponse(TransactionStatus.AUTORISEE), Args(payment, PaymentMethodCodes.CARD));

            shouldContinue.ShouldBeTrue(); // card keeps consulting
            payment.PaymentStatus.ShouldBe(PaymentStatus.Autorized);
            _completeCount.ShouldBeGreaterThanOrEqualTo(1);
            _repo.Verify(x => x.UpdateAsync(payment, It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.AtLeastOnce);
        }

        [Fact]
        public async Task EveryStatusWrite_ShouldUseARequiresNewUnitOfWork()
        {
            var payment = CreatePayment(PaymentMethodCodes.CARD);
            var handler = CreateHandler();

            await handler.HandleStatusResponseAsync(
                payment, StatusResponse(TransactionStatus.AUTORISEE), Args(payment, PaymentMethodCodes.CARD));

            _beginRequiresNew.ShouldNotBeEmpty();
            _beginRequiresNew.ShouldAllBe(requiresNew => requiresNew);
        }

        // ---- AUTORISEE downstream (CASH/CHECK): executor writes must persist too -------------------

        [Fact]
        public async Task Autorisee_CashCheck_Retry_ShouldCommitAutorized_ThenRunExecutorInACommittedUow()
        {
            var payment = CreatePayment(PaymentMethodCodes.FATOURATI);
            _executor
                .Setup(x => x.ExecuteConfirmationAsync(
                    It.IsAny<Payment.Payments.Payment>(),
                    It.IsAny<UpdatePaymentStatusDto>(),
                    It.IsAny<PdvCompleteInfo>(),
                    It.IsAny<TimeoutConfigDto>()))
                .ReturnsAsync(PaymentConfirmationResultDto.Pending(payment.Reference, PaymentStatus.Pending.ToString()));

            var handler = CreateHandler();

            var shouldContinue = await handler.HandleStatusResponseAsync(
                payment,
                StatusResponse(TransactionStatus.AUTORISEE),
                Args(payment, PaymentMethodCodes.FATOURATI, creditorAllowsRetry: true));

            shouldContinue.ShouldBeFalse();
            payment.PaymentStatus.ShouldBe(PaymentStatus.Autorized);

            // The downstream creditor action ran...
            _executor.Verify(x => x.ExecuteConfirmationAsync(
                It.IsAny<Payment.Payments.Payment>(),
                It.IsAny<UpdatePaymentStatusDto>(),
                It.IsAny<PdvCompleteInfo>(),
                It.IsAny<TimeoutConfigDto>()), Times.Once);

            // ...and BOTH the AUTORISEE write and the executor call were wrapped in committed units of
            // work (one for the status write, one around the executor so its own writes persist).
            _beginCount.ShouldBeGreaterThanOrEqualTo(2);
            _completeCount.ShouldBeGreaterThanOrEqualTo(2);

            // The executor performs outbound Fatourati HTTP, so its enclosing unit of work must be
            // NON-transactional (we must not hold a DB transaction across the external call).
            _beginIsTransactional.ShouldContain(t => t == false);
            // The pure status write, by contrast, is committed transactionally.
            _beginIsTransactional.ShouldContain(t => t == true);
        }

        [Fact]
        public async Task Autorisee_CashCheck_Annulation_ShouldRunExecutorAnnulationInACommittedUow()
        {
            var payment = CreatePayment(PaymentMethodCodes.FATOURATI);
            _executor
                .Setup(x => x.ExecuteAnnulationAsync(
                    It.IsAny<Payment.Payments.Payment>(),
                    It.IsAny<UpdatePaymentStatusDto>(),
                    It.IsAny<PdvCompleteInfo>(),
                    It.IsAny<TimeoutConfigDto>(),
                    It.IsAny<bool>()))
                .ReturnsAsync(PaymentConfirmationResultDto.Cancelled(payment.Reference, PaymentStatus.Canceled.ToString()));

            var handler = CreateHandler();

            var shouldContinue = await handler.HandleStatusResponseAsync(
                payment,
                StatusResponse(TransactionStatus.AUTORISEE),
                Args(payment, PaymentMethodCodes.FATOURATI, creditorAllowsAnnulation: true, creditorAllowsRetry: false));

            shouldContinue.ShouldBeFalse();
            payment.PaymentStatus.ShouldBe(PaymentStatus.Autorized);
            _executor.Verify(x => x.ExecuteAnnulationAsync(
                It.IsAny<Payment.Payments.Payment>(),
                It.IsAny<UpdatePaymentStatusDto>(),
                It.IsAny<PdvCompleteInfo>(),
                It.IsAny<TimeoutConfigDto>(),
                It.IsAny<bool>()), Times.Once);
            _completeCount.ShouldBeGreaterThanOrEqualTo(2);
        }
    }
}
