using CMIBills.Payment.BackgroundJobs;
using CMIBills.Payment.BackgroundJobs.Payments;
using CMIBills.Payment.Entities.Payments;
using CMIBills.Payment.Enums.Payments;
using CMIBills.Payment.Helpers;
using CMIBills.Payment.HttpCommunications.Fatourati.Helpers;
using CMIBills.Payment.Payments;
using CMIBills.Payment.Services.Dtos.HttpCommunications.FatouratiStatus;
using CMIBills.Payment.Services.FatouratiApiClients;
using Volo.Abp.BackgroundJobs;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Uow;
using static Org.BouncyCastle.Math.EC.ECCurve;

namespace CMIBills.Payment.Services.PaymentProcessing
{


    public class PaymentStatusHandler : IPaymentStatusHandler, ITransientDependency
    {
        private readonly IPaymentRepository _paymentRepository;
        private readonly IFatouratiApiClient _fatouratiClient;
        private readonly IBackgroundJobManager _backgroundJobManager;
        private readonly IConfiguration _config;
        private readonly ILogger<PaymentStatusHandler> _logger;
        private readonly IPaymentOperationExecutor _paymentOperationExecutor;
        private readonly IUnitOfWorkManager _unitOfWorkManager;

        public PaymentStatusHandler(
            IPaymentRepository paymentRepository,
            IFatouratiApiClient fatouratiClient,
            IBackgroundJobManager backgroundJobManager,
            IConfiguration config,
            ILogger<PaymentStatusHandler> logger,
            IPaymentOperationExecutor paymentOperationExecutor,
            IUnitOfWorkManager unitOfWorkManager)
        {
            _paymentRepository = paymentRepository;
            _fatouratiClient = fatouratiClient;
            _backgroundJobManager = backgroundJobManager;
            _config = config;
            _logger = logger;
            _paymentOperationExecutor = paymentOperationExecutor;
            _unitOfWorkManager = unitOfWorkManager;
        }

        /// <summary>
        /// Runs a database mutation inside its own committed unit of work.
        /// <para>
        /// This handler only ever runs from <see cref="BackgroundJobs.PaymentStatuses.PaymentStatusConsultationJob"/>.
        /// An ABP background job gets NO ambient committing unit of work (the RabbitMQ job queue and
        /// <c>BackgroundJobExecuter</c> open none, and <c>AsyncBackgroundJob&lt;T&gt;</c> is not
        /// <c>IUnitOfWorkEnabled</c>). Reads succeed on an implicit per-operation unit of work, but a
        /// bare <c>UpdateAsync</c> only marks the entity dirty: nothing ever commits it, so the status
        /// change is silently discarded when the job ends. Opening and completing an explicit unit of
        /// work here is what actually persists the write — the same reason
        /// <see cref="BackgroundJobs.Reconciliations.ReconciliationBatchJob"/> does it.
        /// </para>
        /// </summary>
        private async Task RunInUnitOfWorkAsync(Func<Task> action, bool isTransactional = true)
        {
            using var uow = _unitOfWorkManager.Begin(requiresNew: true, isTransactional: isTransactional);
            await action();
            await uow.CompleteAsync();
        }

        /// <summary>
        /// Handles status response from Fatourati
        /// Returns true if should continue with next step, false if final status reached
        /// </summary>
        public async Task<bool> HandleStatusResponseAsync(
            Payments.Payment payment,
            TransactionStatusResponseDto statusResponse,
            PaymentStatusConsultationJobArgs args)
        {
            _logger.LogInformation(
                "Handling status {FatouratiStatus} for payment {PaymentRef}",
                statusResponse.Statut, args.PaymentRef);

            switch (statusResponse.Statut)
            {
                case TransactionStatus.REGLEE:
                    return await HandleConfirmedStatus(payment, statusResponse, args);

                case TransactionStatus.ANNULEE:
                    return await HandleCancelledStatus(payment, statusResponse, args);

                case TransactionStatus.AUTORISEE:
                    return await HandleAuthorizedStatus(payment, statusResponse, args);

                case TransactionStatus.EN_ATTENTE_DE_PAIEMENT:
                    _logger.LogInformation(
                        "Payment {PaymentRef} still pending. Will continue consultation.",
                        args.PaymentRef);
                    return true;

                default:
                    _logger.LogWarning(
                        "Unknown status {Status} for payment {PaymentRef}. Will continue consultation.",
                        statusResponse.Statut, args.PaymentRef);
                    return true;
            }
        }

        private async Task<bool> HandleConfirmedStatus(
            Payments.Payment payment,
            TransactionStatusResponseDto statusResponse,
            PaymentStatusConsultationJobArgs args)
        {
            _logger.LogInformation(
                "Payment {PaymentRef} confirmed by Fatourati. Marking as PAID. Async",
                args.PaymentRef);

            await RunInUnitOfWorkAsync(async () =>
            {
                payment.MarkAsCompleted();
                payment.UpdateSettlementDetails(statusResponse.CodeReconciliation, statusResponse.RefReglement);
                await _paymentRepository.UpdateAsync(payment);
            });

            return false;
        }

        private async Task<bool> HandleCancelledStatus(
            Payments.Payment payment,
            TransactionStatusResponseDto statusResponse,
            PaymentStatusConsultationJobArgs args)
        {
            _logger.LogWarning(
                "Payment {PaymentRef} cancelled/rejected by Fatourati. Async",
                args.PaymentRef);

            await RunInUnitOfWorkAsync(async () =>
            {
                if (args.CreditorAllowsAnnulation)
                {
                    payment.MarkAsCanceled($"Canceled by Fatourati: {statusResponse.Statut} + In Async Status Lookup");
                }
                else
                {
                    payment.MarkAsRejected($"Rejected by Fatourati: {statusResponse.Statut} + In Async Status Lookup");
                }
                payment.UpdateSettlementDetails(statusResponse.CodeReconciliation, statusResponse.RefReglement);
                await _paymentRepository.UpdateAsync(payment);
            });
            return false;
        }

        private async Task<bool> HandleAuthorizedStatus(
            Payments.Payment payment,
            TransactionStatusResponseDto statusResponse,
            PaymentStatusConsultationJobArgs args)
        {
            _logger.LogInformation(
                "Payment {PaymentRef} in AUTHORIZED status. Applying creditor rules based on payment method.",
                args.PaymentRef);

            // Commit the AUTORISEE transition first, in its own transaction, so the status change is
            // durable regardless of what the downstream creditor action does. No external I/O here.
            await RunInUnitOfWorkAsync(async () =>
            {
                payment.MarkAsAutorized();
                await _paymentRepository.UpdateAsync(payment);
            });

            // === CARD PAYMENT LOGIC ===
            if (args.PaymentMethod == PaymentMethodCodes.CARD)
            {

                _logger.LogInformation(
                    "Card payment {PaymentRef} - AUTHORIZED but creditor does NOT allow annulation. Continue consultation.",
                    args.PaymentRef);

                return true; // Continue consultation steps
            }
            // === CASH/CHECK PAYMENT LOGIC ===
            else
            {
                if (args.CreditorAllowsRetry)
                {
                    _logger.LogInformation(
                        "Cash/Check payment {PaymentRef} - AUTHORIZED + Creditor allows retry. Launching PaymentRetryJob.",
                        args.PaymentRef);

                    // ExecuteConfirmationAsync makes its OWN outbound Fatourati calls AND its own DB
                    // writes. Give it a committing unit of work so those writes persist, but keep it
                    // NON-transactional: we must not hold a DB transaction open across the Fatourati
                    // SetConfirmation HTTP call. The executor opens no unit of work of its own (it is
                    // written to run under an ambient one), so there is no nesting/double-commit.
                    await RunInUnitOfWorkAsync(
                        () => _paymentOperationExecutor.ExecuteConfirmationAsync(payment, args.OriginalInput, args.Pdv, args.TimeoutConfig),
                        isTransactional: false);

                    return false; // Stop async consultation, let retry job take over
                }
                else if (args.CreditorAllowsAnnulation)
                {
                    _logger.LogInformation(
                        "Cash/Check payment {PaymentRef} - AUTHORIZED + Creditor allows annulation (no retry). Calling SetAnnulation.",
                        args.PaymentRef);

                    // Same reasoning as the retry branch: ExecuteAnnulationAsync does its own Fatourati
                    // HTTP + writes, so it runs inside a NON-transactional committing unit of work.
                    await RunInUnitOfWorkAsync(
                        () => _paymentOperationExecutor.ExecuteAnnulationAsync(payment, args.OriginalInput, args.Pdv, args.TimeoutConfig),
                        isTransactional: false);

                    return false; //  Stop async consultation, let cancellation  take over
                }
                else
                {
                    _logger.LogWarning(
                        "Cash/Check payment {PaymentRef} - AUTHORIZED but creditor allows neither retry nor annulation.",
                        args.PaymentRef);


                    return false; // Final status
                }
            }
        }
        
        public async Task HandleMaxStepsReachedAsync(
            Payments.Payment payment,
            PaymentStatusConsultationJobArgs args)
        {
            // By design: when the consultation exhausts all steps without a final Fatourati status, the
            // payment is intentionally left Pending (a later reconciliation / manual action resolves it).
            _logger.LogError(
                "Max consultation steps ({MaxSteps}) reached for payment {PaymentRef}. Leaving as Pending (by design).",
                args.MaxSteps, args.PaymentRef);
        }
    }
}