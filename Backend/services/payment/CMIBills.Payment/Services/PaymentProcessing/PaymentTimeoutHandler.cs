using CMIBills.Payment.BackgroundJobs;
using CMIBills.Payment.Entities.Payments;
using CMIBills.Payment.Enums.Payments;
using CMIBills.Payment.Payments.Validations;
using CMIBills.Payment.Services.Dtos.Grpc.Pdv;
using CMIBills.Payment.Services.Dtos.Payments;
using CMIBills.Payment.Services.Dtos.TimeoutConfigs;
using Volo.Abp.BackgroundJobs;
using Volo.Abp.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace CMIBills.Payment.Services.PaymentProcessing;

public class PaymentTimeoutHandler : IPaymentTimeoutHandler, ITransientDependency
{
    private readonly PaymentValidation _paymentValidation;
    private readonly IPaymentRetryService _paymentRetryService;
    private readonly IBackgroundJobManager _backgroundJobManager;
    private readonly ILogger<PaymentTimeoutHandler> _logger;

    public PaymentTimeoutHandler(
        PaymentValidation paymentValidation,
        IPaymentRetryService paymentRetryService,
        IBackgroundJobManager backgroundJobManager,
        ILogger<PaymentTimeoutHandler> logger)
    {
        _paymentValidation = paymentValidation;
        _paymentRetryService = paymentRetryService;
        _backgroundJobManager = backgroundJobManager;
        _logger = logger;
    }

    public async Task<PaymentConfirmationResultDto> HandleTimeoutAsync(
        Payment.Payments.Payment payment,
        UpdatePaymentStatusDto input,
        PdvCompleteInfo pdv,
        TimeoutConfigDto timeoutConfig)
    {
        // OLD: var creditorAllowsRetry = _paymentValidation.CheckCreditorHasRetryAfterTimeoutOption(payment);
        // NEW:
        var creditorAllowsRetry = timeoutConfig.SyncRetriesNumber > 0;
        var creditorAllowsAnnulation = _paymentValidation.CheckCreditorHasAnnulationOption(payment);

        _logger.LogWarning(
            "Fatourati timeout for payment {PaymentRef}. " +
            "PaymentMethod: {PaymentMethod}, " +
            "Creditor allows retry: {CreditorAllowsRetry}, " +
            "allows cancellation: {CreditorAllowsAnnulation}",
            payment.Reference,
            payment.PaymentMethod,
            creditorAllowsRetry,
            creditorAllowsAnnulation);

        if (payment.PaymentMethod == PaymentMethodCodes.CARD)
        {
            return await HandleCardPaymentTimeoutAsync(payment, input, pdv, creditorAllowsRetry, creditorAllowsAnnulation, timeoutConfig);
        }
        else
        {
            return await HandleCashCheckPaymentTimeoutAsync(payment, input, pdv, creditorAllowsRetry, creditorAllowsAnnulation, timeoutConfig);
        }
    }

    private async Task<PaymentConfirmationResultDto> HandleCashCheckPaymentTimeoutAsync(
        Payment.Payments.Payment payment,
        UpdatePaymentStatusDto input,
        PdvCompleteInfo pdv,
        bool creditorAllowsRetry,
        bool creditorAllowsAnnulation,
        TimeoutConfigDto timeoutConfig)
    {
        _logger.LogInformation(
            "Cash/Check payment {PaymentRef} timeout. Launching {MaxRetries} synchronous retries.",
            payment.Reference, timeoutConfig.SyncRetriesNumber);

        int retryDelaySeconds = timeoutConfig.SyncRetryDelayMs / 1000;

        var retryArgs = new BackgroundJobs.Payments.PaymentRetryJobArgs
        {
            PaymentId = payment.Id,
            PaymentRef = input.PaymentRef,
            PaymentStatusObject = input,
            OperationType = PaymentOperationType.Confirmation,
            RetryCount = 0,
            CreatedAt = DateTime.UtcNow,
            Pdv = pdv,
            MaxRetries = timeoutConfig.SyncRetriesNumber,
            RetryDelaySeconds = retryDelaySeconds,
            TimeoutConfig = timeoutConfig,
            CallAnnulationAfterAllFailures = false,
            LaunchAsyncConsultationAfterFailure = true,
            CreditorAllowsRetry = creditorAllowsRetry,
            CreditorAllowsAnnulation = creditorAllowsAnnulation
        };

        return await _paymentRetryService.ExecuteRetriesAsync(retryArgs);
    }

    private async Task<PaymentConfirmationResultDto> HandleCardPaymentTimeoutAsync(
        Payment.Payments.Payment payment,
        UpdatePaymentStatusDto input,
        PdvCompleteInfo pdv,
        bool creditorAllowsRetry,
        bool creditorAllowsAnnulation,
        TimeoutConfigDto timeoutConfig)
    {
        _logger.LogInformation(
            "Card payment {PaymentRef} timeout. Launching {MaxRetries} synchronous retries.",
            payment.Reference, timeoutConfig.SyncRetriesNumber);

        int retryDelaySeconds = timeoutConfig.SyncRetryDelayMs / 1000;

        var retryArgs = new BackgroundJobs.Payments.PaymentRetryJobArgs
        {
            PaymentId = payment.Id,
            PaymentRef = input.PaymentRef,
            PaymentStatusObject = input,
            OperationType = PaymentOperationType.Confirmation,
            RetryCount = 0,
            CreatedAt = DateTime.UtcNow,
            Pdv = pdv,
            MaxRetries = timeoutConfig.SyncRetriesNumber,
            RetryDelaySeconds = retryDelaySeconds,
            TimeoutConfig = timeoutConfig,
            CallAnnulationAfterAllFailures = true,
            LaunchAsyncConsultationAfterFailure = false,
            CreditorAllowsRetry = creditorAllowsRetry,
            CreditorAllowsAnnulation = creditorAllowsAnnulation
        };

        return await _paymentRetryService.ExecuteRetriesAsync(retryArgs);
    }
}
