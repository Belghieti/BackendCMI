using CMIBills.Payment.BackgroundJobs;
using CMIBills.Payment.BackgroundJobs.Payments;
using CMIBills.Payment.Entities.TimeoutConfigs;
using CMIBills.Payment.Enums.Payments;
using CMIBills.Payment.Helpers;
using CMIBills.Payment.HttpCommunications.Fatourati.Helpers;
using CMIBills.Payment.Payments;
using CMIBills.Payment.Services.Dtos.Grpc.Pdv;
using CMIBills.Payment.Services.Dtos.Payments;
using CMIBills.Payment.Services.FatouratiApiClients;
using Volo.Abp.BackgroundJobs;
using Volo.Abp.DependencyInjection;

namespace CMIBills.Payment.Services.PaymentProcessing
{
    public class PaymentRetryService : IPaymentRetryService, ITransientDependency
    {
        private readonly IPaymentRepository _paymentRepository;
        private readonly IBackgroundJobManager _backgroundJobManager;
        private readonly ILogger<PaymentRetryService> _logger;
        private readonly IPaymentOperationExecutor _paymentOperationExecutor;
        private readonly IConfiguration _config;

        public PaymentRetryService(
            IPaymentRepository paymentRepository,
            IFatouratiApiClient fatouratiClient,
            IBackgroundJobManager backgroundJobManager,
            IPaymentOperationExecutor paymentOperationExecutor,
            ILogger<PaymentRetryService> logger,
            IConfiguration config)
        {
            _paymentRepository = paymentRepository;
            _backgroundJobManager = backgroundJobManager;
            _paymentOperationExecutor = paymentOperationExecutor;
            _logger = logger;
            _config = config;
        }

        /// <summary>
        /// Executes synchronous retries with delays and returns the final result
        /// </summary>
        public async Task<PaymentConfirmationResultDto> ExecuteRetriesAsync(PaymentRetryJobArgs args)
        {
            if (args == null)
            {
                _logger.LogError("PaymentRetryJobArgs is null. Job aborted.");
                throw new ArgumentNullException(nameof(args));
            }

            Payments.Payment? payment = await _paymentRepository.FindAsync(args.PaymentId);
            if (payment == null)
            {
                _logger.LogError("Payment {PaymentId} not found in repository.", args.PaymentId);
                throw new InvalidOperationException($"Payment {args.PaymentId} not found");
            }

            // Execute retries synchronously
            for (int attempt = 0; attempt < args.MaxRetries; attempt++)
            {
                // Add delay before retry (except first attempt)
                if (attempt > 0)
                {
                    _logger.LogInformation(
                        "Waiting {Delay} seconds before retry attempt {Attempt}/{MaxRetries} for {PaymentRef}",
                        args.RetryDelaySeconds, attempt + 1, args.MaxRetries, args.PaymentRef);

                    await Task.Delay(TimeSpan.FromSeconds(args.RetryDelaySeconds));
                }

                _logger.LogInformation(
                    "Attempting confirmation retry for payment {PaymentRef} (Attempt {Attempt}/{MaxRetries})...",
                    args.PaymentRef, attempt + 1, args.MaxRetries);

                try
                {
                    
                    // Attempt confirmation
                    var result = await _paymentOperationExecutor.ExecuteConfirmationAsync(
                        payment,
                        args.PaymentStatusObject,
                        args.Pdv,
                        args.TimeoutConfig);

                    _logger.LogInformation(
                        "Retry response received for {PaymentRef} (Attempt {Attempt}/{MaxRetries}): Code={Code}, Message={Message}",
                        args.PaymentRef, attempt + 1, args.MaxRetries, result.Code, result.Message);

                    return result;
                }
                catch (TimeoutException)
                {
                    _logger.LogWarning(
                        "Timeout during confirmation retry for {PaymentRef}, attempt {Attempt}/{MaxRetries}",
                        args.PaymentRef, attempt + 1, args.MaxRetries);

                    // If this is the last retry, handle final timeout
                    if (attempt + 1 >= args.MaxRetries)
                    {
                        return await HandleFinalTimeoutAsync(payment, args);
                    }
                    // Otherwise, continue to next retry
                }
            }
            // Should never reach here, but just in case
            return await HandleFinalTimeoutAsync(payment, args);
        }

        private async Task<PaymentConfirmationResultDto> HandleFinalTimeoutAsync(
            Payments.Payment payment,
            PaymentRetryJobArgs args)
        {
            _logger.LogError(
                "Max retries ({MaxRetries}) reached for payment {PaymentRef}. All confirmation attempts timed out.",
                args.MaxRetries, args.PaymentRef);

            // Refresh payment from DB
            payment = await _paymentRepository.FindAsync(args.PaymentId) ?? payment;
            if (payment == null)
            {
                _logger.LogCritical("Cannot proceed. Payment {PaymentId} not found.", args.PaymentId);
                throw new InvalidOperationException($"Payment {args.PaymentId} not found");
            }

            // Launch async status consultation after all synchronous retries fail
            if (args.LaunchAsyncConsultationAfterFailure)
            {
                return await LaunchAsyncStatusConsultation(payment, args);
            }
            // Try annulation fallback
            else if (args.CallAnnulationAfterAllFailures)
            {
                return await TryAnnulationFallback(payment, args);
            }
            // No fallback configured
            else
            {
                payment.MarkAsFailed(
                    $"Confirmation failed after {args.MaxRetries} timeout retries. No fallback configured.");
                await _paymentRepository.UpdateAsync(payment);

                _logger.LogError(
                    "Payment {PaymentRef} marked as failed — no fallback configured.",
                    args.PaymentRef);

                return PaymentConfirmationResultDto.Failure(
                    payment.Reference,
                    "999",
                    $"La confirmation a échoué après {args.MaxRetries} tentatives de délai d'attente.",
                    payment.PaymentStatus.ToString());
            }
        }

        private async Task<PaymentConfirmationResultDto> LaunchAsyncStatusConsultation(
            Payments.Payment payment,
            PaymentRetryJobArgs args)
        {
            _logger.LogInformation(
                "Launching asynchronous status consultation for {PaymentRef} after synchronous retry failures.",
                args.PaymentRef);

            var stepDelaysSeconds = PaymentHelpers.ParseStepDelays(args.TimeoutConfig.AsyncStepDelaysJson);
            var maxSteps = stepDelaysSeconds.Count - 1;

            payment.MarkAsPending();
            await _paymentRepository.UpdateAsync(payment);

            await _backgroundJobManager.EnqueueAsync(new PaymentStatusConsultationJobArgs
            {
                PaymentId = payment.Id,
                PaymentRef = payment.Reference,
                FatouratiTxRef = payment.ExternalRef,
                CurrentStep = 1,
                MaxSteps = maxSteps,
                StepDelaysSeconds = stepDelaysSeconds,
                TimeoutConfig = args.TimeoutConfig,
                PaymentMethod = payment.PaymentMethod,
                Pdv = args.Pdv,
                OriginalInput = args.PaymentStatusObject,
                CreditorAllowsAnnulation = args.CreditorAllowsAnnulation,
                CreditorAllowsRetry = args.CreditorAllowsRetry,
                CreatedAt = DateTime.UtcNow
            }, delay: TimeSpan.FromSeconds(stepDelaysSeconds[1]));

            _logger.LogInformation(
                "Async status consultation scheduled for {PaymentRef} with {MaxSteps} steps.",
                args.PaymentRef, maxSteps);

            return PaymentConfirmationResultDto.Pending(
                payment.Reference,
                payment.PaymentStatus.ToString());
        }

        private async Task<PaymentConfirmationResultDto> TryAnnulationFallback(
            Payments.Payment payment,
            PaymentRetryJobArgs args)
        {
            try
            {
                _logger.LogInformation(
                    "Confirmation retries exhausted for {PaymentRef} after {MaxRetries} attempts. Launching status consultation (no SetAnnulation applied).",
                    args.PaymentRef, args.MaxRetries);

                args.PaymentStatusObject.FailureReason =
                    $"All confirmation attempts ({args.MaxRetries}) timed out. Status consultation fallback.";

                // req 2026-07-03: like the creditor-error case, the setConfirmation-timeout fallback must
                // NOT apply a SetAnnulation. launchConsultationOnFailure: true routes ExecuteAnnulationAsync
                // straight to status consultation (self-heal) instead of cancelling the transaction.
                var result = await _paymentOperationExecutor.ExecuteAnnulationAsync(
                    payment,
                    args.PaymentStatusObject,
                    args.Pdv,
                    args.TimeoutConfig,
                    launchConsultationOnFailure: true);

                _logger.LogInformation(
                    "Status consultation launched for {PaymentRef}. Result Code={Code}",
                    args.PaymentRef, result.Code);

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Exception during annulation fallback for payment {PaymentRef}",
                    args.PaymentRef);

                payment.MarkAsFailed(
                    $"Max retries reached (all timed out). Annulation failed: {ex.Message}");
                await _paymentRepository.UpdateAsync(payment);

                return PaymentConfirmationResultDto.Failure(
                    payment.Reference,
                    "999",
                    $"Annulation fallback failed: {ex.Message}",
                    payment.PaymentStatus.ToString());
            }
        }
    }
}