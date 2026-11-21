using CMIBills.Payment.Entities.Payments;
using CMIBills.Payment.Enums.Payments;
using CMIBills.Payment.Helpers;
using CMIBills.Payment.HttpCommunications.Fatourati.Helpers;
using CMIBills.Payment.Payments;
using CMIBills.Payment.Services.Dtos.HttpCommunications.FatouratiStatus;
using CMIBills.Payment.Services.Dtos.Payments;
using CMIBills.Payment.Services.FatouratiApiClients;
using CMIBills.Payment.Services.PaymentProcessing;
using Volo.Abp.BackgroundJobs;
using Volo.Abp.DependencyInjection;

namespace CMIBills.Payment.BackgroundJobs.PaymentStatuses
{
    /// <summary>
    /// Background job for asynchronous payment status consultation
    /// Implements step-based retry mechanism according to specification
    /// </summary>
    public class PaymentStatusConsultationJob : AsyncBackgroundJob<PaymentStatusConsultationJobArgs>, ITransientDependency
    {
        private readonly IPaymentRepository _paymentRepository;
        private readonly IFatouratiStatusApiClient _fatouratiStatusClient;
        private readonly IBackgroundJobManager _backgroundJobManager;
        private readonly IPaymentStatusHandler _paymentStatusHandler;
        private readonly ILogger<PaymentStatusConsultationJob> _logger;

        public PaymentStatusConsultationJob(
            IPaymentRepository paymentRepository,
            IFatouratiStatusApiClient fatouratiStatusClient,
            IBackgroundJobManager backgroundJobManager,
            IPaymentStatusHandler paymentStatusHandler,
            ILogger<PaymentStatusConsultationJob> logger)
        {
            _paymentRepository = paymentRepository;
            _fatouratiStatusClient = fatouratiStatusClient;
            _backgroundJobManager = backgroundJobManager;
            _paymentStatusHandler = paymentStatusHandler;
            _logger = logger;
        }

        public override async Task ExecuteAsync(PaymentStatusConsultationJobArgs args)
        {
            if (args == null)
            {
                _logger.LogError("PaymentStatusConsultationJobArgs is null. Job aborted.");
                return;
            }

            _logger.LogInformation(
                "Starting status consultation for payment {PaymentRef} - Step {Step}/{MaxSteps}",
                args.PaymentRef, args.CurrentStep, args.MaxSteps);

            try
            {
                var payment = await _paymentRepository.FindAsync(args.PaymentId);
                if (payment == null)
                {
                    _logger.LogError("Payment {PaymentId} not found in repository.", args.PaymentId);
                    return;
                }

                // Skip if payment is no longer in Pending status
                if (payment.PaymentStatus != PaymentStatus.Pending && payment.PaymentStatus != PaymentStatus.Autorized)
                {
                    _logger.LogWarning(
                        "Payment {PaymentRef} no longer in Pending status (current: {Status}). Skipping consultation.",
                        args.PaymentRef, payment.PaymentStatus);
                    return;
                }

                // Consult Fatourati status
                var statusResponse = await _fatouratiStatusClient.ConsultTransactionStatusAsync(
                    args.FatouratiTxRef,
                    payment.RefTxSysPmt);

                args.LastConsultationAt = DateTime.UtcNow;

                _logger.LogInformation(
                    "Status received for {PaymentRef}: Status={Status}",
                    args.PaymentRef, statusResponse.Statut);

                // Handle status based on payment method
                var shouldContinue = await _paymentStatusHandler.HandleStatusResponseAsync(
                    payment,
                    statusResponse,
                    args);

                // Schedule next step if needed
                if (shouldContinue && args.CurrentStep < args.MaxSteps)
                {
                    await ScheduleNextStep(args);
                }
                else if (!shouldContinue)
                {
                    _logger.LogInformation(
                        "Status consultation completed for {PaymentRef}. Final status reached.",
                        args.PaymentRef);
                }
                else
                {
                    _logger.LogWarning(
                        "Max steps ({MaxSteps}) reached for payment {PaymentRef}. Status still pending.",
                        args.MaxSteps, args.PaymentRef);

                    await _paymentStatusHandler.HandleMaxStepsReachedAsync(payment, args);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Error during status consultation for {PaymentRef}, step {Step}/{MaxSteps}",
                    args.PaymentRef, args.CurrentStep, args.MaxSteps);

                // Continue with next step even if consultation fails
                if (args.CurrentStep < args.MaxSteps)
                {
                    await ScheduleNextStep(args);
                }
            }
        }

        private async Task ScheduleNextStep(PaymentStatusConsultationJobArgs args)
        {
            args.CurrentStep++;

            var delaySeconds = args.CurrentStep < args.StepDelaysSeconds.Count
                ? args.StepDelaysSeconds[args.CurrentStep]
                : args.StepDelaysSeconds.Last();

            _logger.LogInformation(
                "Scheduling next consultation for {PaymentRef} - Step {Step}/{MaxSteps} in {Delay} seconds",
                args.PaymentRef, args.CurrentStep, args.MaxSteps, delaySeconds);

            await _backgroundJobManager.EnqueueAsync(
                args,
                delay: TimeSpan.FromSeconds(delaySeconds));
        }
    }
}