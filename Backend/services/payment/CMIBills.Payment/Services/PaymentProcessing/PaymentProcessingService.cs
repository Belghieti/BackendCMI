using CMIBills.Payment;
using CMIBills.Payment.BackgroundJobs;
using CMIBills.Payment.BackgroundJobs.Payments;
using CMIBills.Payment.BackgroundJobs.PaymentStatuses;
using CMIBills.Payment.Entities.Payments;
using CMIBills.Payment.Entities.TimeoutConfigs;
using CMIBills.Payment.Enums.Actors;
using CMIBills.Payment.Enums.Payments;
using CMIBills.Payment.Grpc.InBound.Services;
using CMIBills.Payment.Helpers;
using CMIBills.Payment.HttpCommunications.Fatourati.Helpers;
using CMIBills.Payment.Payments;
using CMIBills.Payment.Payments.Validations;
using CMIBills.Payment.Services.Dtos.Grpc.Pdv;
using CMIBills.Payment.Services.Dtos.HttpCommunications.Fatourati;
using CMIBills.Payment.Services.Dtos.HttpCommunications.FatouratiStatus;
using CMIBills.Payment.Services.Dtos.Payments;
using CMIBills.Payment.Services.Dtos.TimeoutConfigs;
using CMIBills.Payment.Services.FatouratiApiClients;
using CMIBills.Payment.Services.TimeoutConfigs;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.BackgroundJobs;
using Volo.Abp.DependencyInjection;
using static CMIBills.Payment.Permissions.PaymentPermissions;

namespace CMIBills.Payment.Services.PaymentProcessing
{
    [RemoteService(IsEnabled = false)]
    public class PaymentProcessingService : ApplicationService, IPaymentProcessingService, ITransientDependency
    {
        private readonly IPaymentRepository _paymentRepository;
        private readonly IFatouratiApiClient _fatouratiClient;
        private readonly IFatouratiStatusApiClient _fatouratiStatusClient;
        private readonly IBackgroundJobManager _backgroundJobManager;
        private readonly ILogger<PaymentProcessingService> _logger;
        private readonly PaymentValidation _paymentValidation;
        private readonly MerchantConfigService _merchantConfigService;
        private readonly ITimeoutConfigAppService _timeoutConfigService;
        private readonly IPaymentRetryService _paymentRetryService;
        private readonly IPaymentOperationExecutor _paymentOperationExecutor;
        private readonly IConfiguration _config;
        private readonly IPaymentTimeoutHandler _timeoutHandler;

        public PaymentProcessingService(
            IPaymentRepository paymentRepository,
            IFatouratiApiClient fatouratiClient,
            IBackgroundJobManager backgroundJobManager,
            PaymentValidation paymentValidation,
            MerchantConfigService merchantConfigService,
            ILogger<PaymentProcessingService> logger,
            IConfiguration config,
            ITimeoutConfigAppService timeoutConfigService,
            IFatouratiStatusApiClient fatouratiStatusClient,
            IPaymentRetryService paymentRetryService,
            IPaymentOperationExecutor paymentOperationExecutor,
            IPaymentTimeoutHandler timeoutHandler)
        {
            _paymentRepository = paymentRepository;
            _fatouratiClient = fatouratiClient;
            _backgroundJobManager = backgroundJobManager;
            _paymentValidation = paymentValidation;
            _merchantConfigService = merchantConfigService;
            _logger = logger;
            _config = config;
            _fatouratiStatusClient = fatouratiStatusClient;
            _timeoutConfigService = timeoutConfigService;
            _paymentRetryService = paymentRetryService;
            _paymentOperationExecutor = paymentOperationExecutor;
            _timeoutHandler = timeoutHandler;
        }

        public async Task<PaymentConfirmationResultDto> ProcessPaymentConfirmationAsync(
            Payment.Payments.Payment payment,
            UpdatePaymentStatusDto input)
        {
            var pdv = await _merchantConfigService.GetPdvByCodeAsync(payment.PdvCode);
            if (pdv == null)
            {
                throw new BusinessException(
                    code: PaymentErrorCodes.PAYMENT_PDV_NOT_FOUND,
                    message: $"No PDV found with code {payment.PdvCode}");
            }

            // --- 1. Validate amounts & canal ---
            _paymentValidation.ValidateAmount(
                payment.TotalAmount,
                input.MontantTotalTTC,
                "TOTAL_AMOUNT_MISMATCH",
                "Total amount mismatch");

            _paymentValidation.ValidateEquality(
                payment.PdvCode,
                input.CanalId,
                "CANAL_MISMATCH",
                "Pdv reference and Canal ID mismatch");

            var timeoutConfig = await GetTimeoutConfigAsync(payment, pdv);

            // Ensure CodeAutorisation / NumAutorisationPwcd carry a value before they
            // are consumed by RefTxSysPmt generation and the Fatourati request mappers.
            ApplyAuthorizationDefaults(input);

            // --- 2. Compute state changes set RefTxSysPmt and update state ---
            var hasStateChanged = false;

            if (string.IsNullOrWhiteSpace(payment.RefTxSysPmt))
            {
                payment.RefTxSysPmt = PaymentHelpers.GenerateRefTxSysPmt(payment, input);
                hasStateChanged = true;
            }

            if (!string.IsNullOrWhiteSpace(input.EmpreintPaiement))
            {
                payment.ExtraProperties["EmpreintPaiement"] = input.EmpreintPaiement;
                hasStateChanged = true;
            }

            if (input.IsSuccess)
            {
                payment.MarkAsAutorized();
                hasStateChanged = true;
            }

            if (hasStateChanged)
            {
                await _paymentRepository.UpdateAsync(payment);
            }


            if (input.IsSuccess)
            {
                try
                {
                    var result = await _paymentOperationExecutor.ExecuteConfirmationAsync(payment, input, pdv, timeoutConfig);
                    return result;
                }
                catch (TimeoutException)
                {
                    return await HandleFatouratiTimeout(payment, input, pdv, timeoutConfig);
                }
            }
            else
            {
                return await HandleSetConfirmationWithEchecAutorisation(payment, input, pdv, timeoutConfig);
            }

        }



        public async Task<PaymentConfirmationResultDto> ProcessPaymentAnnulationAsync(
            Payment.Payments.Payment payment,
            UpdatePaymentStatusDto input,
            bool launchConsultationOnFailure = false)
        {
            if (!PaymentHelpers.CanTransitionToCancelation(payment.PaymentStatus))
            {
                throw new BusinessException(
                    code: PaymentErrorCodes.PAYMENT_INVALID_STATE_FOR_CANCELLATION,
                    message: $"Payment {payment.Reference} cannot be cancelled from status {payment.PaymentStatus}");
            }

            var pdv = await _merchantConfigService.GetPdvByCodeAsync(payment.PdvCode);
            if (pdv == null)
            {
                throw new BusinessException(
                    code: PaymentErrorCodes.PAYMENT_PDV_NOT_FOUND,
                    message: $"No PDV found with code {payment.PdvCode}");
            }

            var timeoutConfig = await GetTimeoutConfigAsync(payment, pdv);

            // Ensure CodeAutorisation / NumAutorisationPwcd carry a value before they
            // are consumed by the Fatourati annulation request mapper.
            ApplyAuthorizationDefaults(input);

            try
            {
                return await _paymentOperationExecutor.ExecuteAnnulationAsync(
                    payment, input, pdv, timeoutConfig, launchConsultationOnFailure);
            }
            catch (TimeoutException ex)
            {
                if (launchConsultationOnFailure)
                {
                    // Internal confirmation-timeout flow: we don't know if Fatourati
                    // ultimately processed the annulation — fall back to async consultation.
                    _logger.LogWarning(
                        ex,
                        "Annulation timeout for payment {PaymentRef}. Launching async status consultation.",
                        payment.Reference);
                    return await _paymentOperationExecutor.LaunchAsyncStatusConsultationAsync(
                        payment, input, pdv, timeoutConfig);
                }

                // Explicit user-initiated cancel: return the timeout as-is. No polling.
                _logger.LogWarning(
                    ex,
                    "Annulation timed out for payment {PaymentRef}. Returning failure without consultation.",
                    payment.Reference);
                return PaymentConfirmationResultDto.Failure(
                    payment.Reference,
                    "ANNULATION_TIMEOUT",
                    "Annulation request timed out. Please retry.",
                    payment.PaymentStatus?.ToString() ?? string.Empty);
            }
        }

        /// <summary>
        /// Handles timeout when calling Fatourati APIs (SetConfirmation/SetAnnulation)
        /// Implements the specification for Cash/Check and Card payment methods
        /// </summary>
        public async Task<PaymentConfirmationResultDto> HandleFatouratiTimeout(
            Payment.Payments.Payment payment,
            UpdatePaymentStatusDto input,
            PdvCompleteInfo pdv,
            TimeoutConfigDto timeoutConfig)
        {
            // Delegate to shared timeout handler service
            return await _timeoutHandler.HandleTimeoutAsync(payment, input, pdv, timeoutConfig);
        }

        private async Task<PaymentConfirmationResultDto> HandleCashCheckPaymentTimeout(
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

            // Convert Ms to Seconds for the Job Args
            int retryDelaySeconds = timeoutConfig.SyncRetryDelayMs / 1000;

            var retryArgs = new PaymentRetryJobArgs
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

            // Execute retries synchronously through the service and return the result
            return await _paymentRetryService.ExecuteRetriesAsync(retryArgs);
        }

        private async Task<PaymentConfirmationResultDto> HandleCardPaymentTimeout(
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

            // Convert Ms to Seconds for the Job Args
            int retryDelaySeconds = timeoutConfig.SyncRetryDelayMs / 1000;

            var retryArgs = new PaymentRetryJobArgs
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

            // Execute retries synchronously through the service and return the result
            return await _paymentRetryService.ExecuteRetriesAsync(retryArgs);
        }

        


        private async Task<TimeoutConfigDto> GetTimeoutConfigAsync(Payment.Payments.Payment payment, PdvCompleteInfo pdv)
        {
            try
            {
                var config = await _timeoutConfigService.GetResolvedAsync(
                    new ResolveTimeoutConfigInput(ActorType.PDV, pdv.ActorId)
                );

                _logger.LogInformation(
                    "Using timeout config from DB: Code={Code}, SyncRetries={SyncRetries}, AsyncEnabled={AsyncEnabled}",
                    config.Code, config.SyncRetriesNumber, config.AsyncEnabled);

                return config;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to load timeout config from DB. Falling back to appsettings.");

                // Fallback to appsettings
                return new TimeoutConfigDto
                {
                    Code = "APPSETTINGS_FALLBACK",
                    ActorType = null,
                    ActorId = null,
                    IsDefault = false,
                    IsEnabled = true,
                    SyncTimeoutSeconds = _config.GetValue<int?>("RemoteServices:FatouratiService:TimeOut:SyncTimeoutSeconds") ?? 30,
                    SyncRetriesNumber = _config.GetValue<int?>("RemoteServices:FatouratiService:TimeOut:SyncRetriesNumber") ?? 3,
                    SyncRetryDelayMs = _config.GetValue<int?>("RemoteServices:FatouratiService:TimeOut:SyncRetryDelayMs")?? 60000,
                    AsyncEnabled = _config.GetValue<bool?>("RemoteServices:FatouratiService:TimeOut:AsyncEnabled") ?? true,
                    AsyncStepDelaysJson = GetConfiguredStepDelaysJson(),
                    MaxSyncConsultationRetries =_config.GetValue<int?>("RemoteServices:FatouratiService:TimeOut:MaxSyncConsultationRetries") ?? 2
                };
            }
        }

        /// <summary>
        /// Applies default authorization values to the confirmation/cancellation input.
        /// When the TPE input omits <see cref="UpdatePaymentStatusDto.CodeAutorisation"/> or
        /// <see cref="UpdatePaymentStatusDto.NumAutorisationPwcd"/> (empty or null), each one
        /// falls back to its configured default (appsettings) or "000000" when not configured.
        /// </summary>
        private void ApplyAuthorizationDefaults(UpdatePaymentStatusDto input)
        {
            if (string.IsNullOrWhiteSpace(input.CodeAutorisation))
            {
                var configured = _config.GetValue<string>(PaymentConsts.ConfigKeyDefaultCodeAutorisation);
                input.CodeAutorisation = string.IsNullOrWhiteSpace(configured)
                    ? PaymentConsts.DefaultCodeAutorisation
                    : configured;
            }

            if (string.IsNullOrWhiteSpace(input.NumAutorisationPwcd))
            {
                var configured = _config.GetValue<string>(PaymentConsts.ConfigKeyDefaultNumAutorisationPwcd);
                input.NumAutorisationPwcd = string.IsNullOrWhiteSpace(configured)
                    ? PaymentConsts.DefaultNumAutorisationPwcd
                    : configured;
            }
        }

        private string GetConfiguredStepDelaysJson()
        {
            var configSteps = _config.GetSection("RemoteServices:FatouratiService:TimeOut:AsyncStepDelaysMinutes")
                .Get<List<int>>();

            var steps = configSteps?.Any() == true ? configSteps : new List<int> { 0, 60, 180, 600, 3600, 7200 };

            return System.Text.Json.JsonSerializer.Serialize(steps);
        }

        

        public async Task ConfirmMonetiqueCancellationAsync(ConfirmA2ACancellationRequest request)
        {
            var payment = await _paymentRepository.FindByReferenceAsync(request.PaymentRef);
            if (payment == null)
            {
                throw new BusinessException(
                    code: PaymentErrorCodes.PAYMENT_NOT_FOUND,
                    message: $"Payment {request.PaymentRef} not found");
            }

            if (payment.PaymentMethod == PaymentMethodCodes.CARD)
            {
                if (string.Equals(
                    request.CancellationType?.Replace(" ", ""),
                    "reversal",
                    StringComparison.OrdinalIgnoreCase))
                {
                    if (request.CancellationSuccess)
                    {
                        _logger.LogInformation(
                            "TPE confirmed successful monetique reversal for {PaymentRef}",
                            request.PaymentRef);
                        payment.MarkAsReversal($"{payment.FailureReason} + Monetique cancellation reversal success: {request.CancellationMessage}");
                    }
                    else
                    {
                        _logger.LogWarning("TPE reported failed reversal for {PaymentRef}. Reason: {Reason}",
                                request.PaymentRef, request.CancellationMessage);

                        payment.SetFailureReason($"{payment.FailureReason} + TPE failed  reversal cancellation: {request.CancellationMessage}");

                    }
                    await _paymentRepository.UpdateAsync(payment);
                }
                else if (string.Equals(
                    request.CancellationType?.Replace(" ", ""),
                    "void",
                    StringComparison.OrdinalIgnoreCase))
                {
                    if (request.CancellationSuccess)
                    {
                        _logger.LogInformation(
                            "TPE confirmed successful monetique void for {PaymentRef}", request.PaymentRef);
                        payment.MarkAsCanceled($"{payment.FailureReason} + Monetique cancellation void success: {request.CancellationMessage}");
                    }
                    else
                    {
                        _logger.LogWarning("TPE reported failed void for {PaymentRef}. Reason: {Reason}",
                            request.PaymentRef, request.CancellationMessage);
                        payment.MarkAsVoid($"{payment.FailureReason} + TPE failed void cancellation: {request.CancellationMessage}");
                    }
                    await _paymentRepository.UpdateAsync(payment);
                }
                else
                {
                    throw new BusinessException(
                        code: PaymentErrorCodes.PAYMENT_UNKNOWN_CANCELLATION_TYPE,
                        message: $"Unknown cancellation type: {request.CancellationType}");
                }
            }
        }


        public async Task<PaymentConfirmationResultDto> HandleSetConfirmationWithEchecAutorisation(
            Payment.Payments.Payment payment,
            UpdatePaymentStatusDto input,
            PdvCompleteInfo pdv,
            TimeoutConfigDto timeoutConfig)
        {
            var request = FatouratiRequestMapper.ToSetConfirmationRequest(payment, input, pdv);
            var response = await _fatouratiClient.SetConfirmationAsync(request, timeoutConfig.SyncTimeoutSeconds);

            return await ProcessConfirmationWithEchecAutorisationResponse(payment, response, input, pdv, timeoutConfig);
        }

        public async Task<PaymentConfirmationResultDto> ProcessConfirmationWithEchecAutorisationResponse(
                Payment.Payments.Payment payment,
            SetConfirmationResponse response,
            UpdatePaymentStatusDto input,
            PdvCompleteInfo pdv,
            TimeoutConfigDto timeoutConfig)
        {
            if (PaymentHelpers.IsConfirmationSuccessCode(response.CodeRetour))
            {
                payment.MarkAsFailed($"Echec Autorisation From TPE: {response.Msg}");
                await _paymentRepository.UpdateAsync(payment);

                return PaymentConfirmationResultDto.Failure(
                    payment.Reference,
                    response.CodeRetour,
                    $"Transaction annulée depuis le TPE avec succès.",
                    payment.PaymentStatus.ToString());
            }
            else
            {
                payment.MarkAsFailed($"Error Confirming Echec Autorisation From TPE: {response.Msg}");
                await _paymentRepository.UpdateAsync(payment);

                return PaymentConfirmationResultDto.Failure(
                    payment.Reference,
                    response.CodeRetour,
                    $"Échec de l’annulation de la transaction depuis le TPE: {response.Msg}",
                    payment.PaymentStatus.ToString());
            }
        }
    }
}