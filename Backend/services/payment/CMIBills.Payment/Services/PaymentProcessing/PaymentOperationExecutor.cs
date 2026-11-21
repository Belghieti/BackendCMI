using CMIBills.Payment.BackgroundJobs;
using CMIBills.Payment.Entities.Payments;
using CMIBills.Payment.Enums.Payments;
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
using Volo.Abp.BackgroundJobs;
using Volo.Abp.DependencyInjection;

namespace CMIBills.Payment.Services.PaymentProcessing
{
    public class PaymentOperationExecutor : IPaymentOperationExecutor, ITransientDependency 
    {
        private readonly IPaymentRepository _paymentRepository;
        private readonly IFatouratiApiClient _fatouratiClient;
        private readonly IFatouratiStatusApiClient _fatouratiStatusClient;
        private readonly PaymentValidation _paymentValidation;
        private readonly IBackgroundJobManager _backgroundJobManager;
        private readonly ILogger<PaymentOperationExecutor> _logger;

        public PaymentOperationExecutor(
            IPaymentRepository paymentRepository,
            IFatouratiApiClient fatouratiClient,
            IFatouratiStatusApiClient fatouratiStatusClient,
            PaymentValidation paymentValidation,
            IBackgroundJobManager backgroundJobManager,
            ILogger<PaymentOperationExecutor> logger)
        {
            _paymentRepository = paymentRepository;
            _fatouratiClient = fatouratiClient;
            _fatouratiStatusClient = fatouratiStatusClient;
            _paymentValidation = paymentValidation;
            _backgroundJobManager = backgroundJobManager;
            _logger = logger;
        }

        public async Task<PaymentConfirmationResultDto> ExecuteConfirmationAsync(
            Payment.Payments.Payment payment,
            UpdatePaymentStatusDto input,
            PdvCompleteInfo pdv,
            TimeoutConfigDto timeoutConfig)
        {
            var request = FatouratiRequestMapper.ToSetConfirmationRequest(payment, input, pdv);
            var response = await _fatouratiClient.SetConfirmationAsync(request, timeoutConfig.SyncTimeoutSeconds);

            return await ProcessConfirmationResponse(payment, response, input, pdv, timeoutConfig);

        }

        public async Task<PaymentConfirmationResultDto> ExecuteAnnulationAsync(
            Payment.Payments.Payment payment,
            UpdatePaymentStatusDto input,
            PdvCompleteInfo pdv,
            TimeoutConfigDto timeoutConfig,
            bool launchConsultationOnFailure = false)
        {
            var creditorAllowsAnnulation = _paymentValidation.CheckCreditorHasAnnulationOption(payment);

            // ---------------------------------------------------------------------------------
            // Internal confirmation flow (creditor error 908/909/910, or setConfirmation timeout).
            // On a confirmation failure the transaction is usually still AUTORISEE (authorized, not
            // settled) and would settle on its own; sending a SetAnnulation here can cancel a good
            // transaction (race). So — REGARDLESS of the creditor annulation option — we do NOT apply
            // the annulation: we go straight to status consultation and let it self-heal
            // (REGLEE -> Completed, ANNULEE -> Cancelled/Rejected). Same behaviour as the timeout case.
            //
            // DISABLED (req 2026-07-03): previously, when the creditor allowed annulation, this
            // internal flow sent a SetAnnulation before consulting:
            //     var req  = FatouratiRequestMapper.ToSetAnnulationRequest(payment, input);
            //     var resp = await _fatouratiClient.SetAnnulationAsync(req);
            //     return await ProcessAnnulationResponse(payment, resp, input, timeoutConfig, pdv, true);
            // Kept commented for easy revert.
            // ---------------------------------------------------------------------------------
            if (launchConsultationOnFailure)
            {
                _logger.LogInformation(
                    "Internal flow for payment {PaymentRef}: not applying SetAnnulation. Launching status consultation.",
                    payment.Reference);

                if (payment.PaymentMethod == PaymentMethodCodes.CARD)
                {
                    return await LaunchSyncStatusConsultation(payment, input, pdv, creditorAllowsAnnulation, timeoutConfig);
                }
                return await LaunchAsyncStatusConsultation(payment, input, pdv, creditorAllowsAnnulation, timeoutConfig);
            }

            // ---- Explicit user-initiated cancel (TPE / Backoffice / Aggregator) only ----
            if (!creditorAllowsAnnulation)
            {
                _logger.LogInformation(
                    "Annulation not supported by creditor for payment {PaymentRef}. Returning failure without consultation.",
                    payment.Reference);
                return PaymentConfirmationResultDto.Failure(
                    payment.Reference,
                    "ANNULATION_NOT_SUPPORTED",
                    "Annulation not supported by creditor for this payment.",
                    payment.PaymentStatus?.ToString() ?? string.Empty);
            }

            var annulationRequest = FatouratiRequestMapper.ToSetAnnulationRequest(payment, input);
            var response = await _fatouratiClient.SetAnnulationAsync(annulationRequest);

            return await ProcessAnnulationResponse(payment, response, input, timeoutConfig, pdv, launchConsultationOnFailure);
        }

        private async Task<PaymentConfirmationResultDto> ProcessConfirmationResponse(
            Payment.Payments.Payment payment,
            SetConfirmationResponse response,
            UpdatePaymentStatusDto input,
            PdvCompleteInfo pdv,
            TimeoutConfigDto timeoutConfig)
        {
            // TODO: Remove after mobile testing - Force CANCEL_MONETIQUE response
            //if (payment.PaymentMethod == PaymentMethodCodes.CARD)
            //{
            //    payment.MarkAsRejected("Mock: Forced cancel monétique for testing");
            //    await _paymentRepository.UpdateAsync(payment);
            //    return PaymentConfirmationResultDto.RequireMonetiqueCancellation(
            //        payment.Reference,
            //        "Reversal",
            //        "999",
            //        "Mock: La transaction nécessite une annulation monétique.");
            //}

            if (PaymentHelpers.IsConfirmationSuccessCode(response.CodeRetour))
            {
                payment.MarkAsCompleted();
                payment.UpdateSettlementDetails(response.CodeReconciliation, response.RefReglement);
                await _paymentRepository.UpdateAsync(payment);

                return PaymentConfirmationResultDto.Success(
                    payment.Reference,
                    response.CodeRetour,
                    response.Msg,
                    payment.PaymentStatus.ToString());
            }
            // Codes 908, 909, 910: Creditor errors - all handled as timeout
            else if (PaymentHelpers.IsCreditorErrorCode(response.CodeRetour))
            {
                return await HandleCreditorTimeout(payment, response, input, pdv, timeoutConfig);
            }
            // Other rejection codes from fatourati
            else
            {
                return await HandleFatouratiError(payment, response, input, pdv, timeoutConfig);
            }
        }


        private async Task<PaymentConfirmationResultDto> ProcessAnnulationResponse(
            Payment.Payments.Payment payment,
            SetAnnulationResponse response,
            UpdatePaymentStatusDto input,
            TimeoutConfigDto timeoutConfig,
            PdvCompleteInfo pdv,
            bool launchConsultationOnFailure)
        {
            if (PaymentHelpers.IsCancellationSuccessCode(response.CodeRetour))
            {

                if (payment.PaymentMethod == PaymentMethodCodes.CARD)
                {
                    payment.MarkAsVoid("Payment cancelled Waiting Void Terminal Cancellation");
                    payment.UpdateSettlementDetails(response.CodeReconciliation, response.RefReglement);
                    await _paymentRepository.UpdateAsync(payment);

                    return PaymentConfirmationResultDto.RequireMonetiqueCancellation(
                        payment.Reference,
                        payment.PaymentStatus.ToString(),
                        response.CodeRetour);
                }

                payment.MarkAsCanceled($"{payment.FailureReason}, Payment cancelled");
                payment.UpdateSettlementDetails(response.CodeReconciliation, response.RefReglement);
                await _paymentRepository.UpdateAsync(payment);

                return PaymentConfirmationResultDto.Cancelled(
                    payment.Reference,
                    payment.PaymentStatus.ToString());
            }

            // Annulation failed at Fatourati. Branching depends on the caller:
            //  - Internal confirmation-timeout flow → consult status to learn the real state.
            //  - Explicit user-initiated cancel → return as-is, no polling.
            if (launchConsultationOnFailure)
            {
                return await LaunchAsyncStatusConsultation(payment, input, pdv, true, timeoutConfig, false);
            }

            _logger.LogWarning(
                "SetAnnulation rejected by Fatourati for payment {PaymentRef} (code {Code}). Returning failure without consultation.",
                payment.Reference, response.CodeRetour);
            return PaymentConfirmationResultDto.Failure(
                payment.Reference,
                response.CodeRetour,
                $"Annulation rejected by Fatourati: {response.Msg}",
                payment.PaymentStatus?.ToString() ?? string.Empty);
        }

        private async Task<PaymentConfirmationResultDto> HandleFatouratiError(
            Payment.Payments.Payment payment,
            SetConfirmationResponse response,
            UpdatePaymentStatusDto input,
            PdvCompleteInfo pdv,
            TimeoutConfigDto timeoutConfig)
        {
            _logger.LogWarning($"Creditor system error {response.CodeRetour} for payment {payment.Reference}.");

            if (payment.PaymentMethod == PaymentMethodCodes.CARD)
            {
                payment.MarkAsRejected($"Confirmation rejected: {response.CodeRetour} + {response.Msg} + Nécessite annulation monétique.");
                await _paymentRepository.UpdateAsync(payment);

                return PaymentConfirmationResultDto.RequireMonetiqueCancellation(
                            payment.Reference,
                            "Reversal",
                            response.CodeRetour,
                            $"Confirmation Rejeté: {response.Msg}, La transaction nécessite une annulation monétique.");
            }
            else
            {
                payment.MarkAsRejected($"Confirmation rejected: {response.Msg}");
                await _paymentRepository.UpdateAsync(payment);

                return PaymentConfirmationResultDto.Rejected(
                    payment.Reference,
                    response.CodeRetour,
                    $"Confirmation Rejeté: {response.Msg}",
                    payment.PaymentStatus.ToString());
            }
        }

        private async Task<PaymentConfirmationResultDto> HandleCreditorTimeout(
            Payment.Payments.Payment payment,
            SetConfirmationResponse response,
            UpdatePaymentStatusDto input,
            PdvCompleteInfo pdv,
            TimeoutConfigDto timeoutConfig)
        {
            _logger.LogWarning("Creditor error ({Code}) for payment {PaymentRef}. Triggering annulation flow.", response.CodeRetour, payment.Reference);

            // The TPE confirmation input already carries EmpreintPaiement / CodeAutorisation, so reuse it
            // directly instead of rebuilding from the payment entity (which doesn't persist those fields).
            // Internal post-confirmation-timeout flow → enable status consultation as a fallback
            // when the annulation cannot complete cleanly.
            return await ExecuteAnnulationAsync(payment, input, pdv, timeoutConfig, launchConsultationOnFailure: true);
        }

        public async Task<PaymentConfirmationResultDto> LaunchAsyncStatusConsultationAsync(
            Payment.Payments.Payment payment,
            UpdatePaymentStatusDto input,
            PdvCompleteInfo pdv,
            TimeoutConfigDto timeoutConfig)
        {
            var creditorAllowsAnnulation = _paymentValidation.CheckCreditorHasAnnulationOption(payment);
            return await LaunchAsyncStatusConsultation(payment, input, pdv, creditorAllowsAnnulation, timeoutConfig);
        }

        private async Task<PaymentConfirmationResultDto> LaunchAsyncStatusConsultation(
            Payment.Payments.Payment payment,
            UpdatePaymentStatusDto input,
            PdvCompleteInfo pdv,
            bool creditorAllowsAnnulation,
            TimeoutConfigDto timeoutConfig,
            bool updatePaymentStatus = true)
        {
            if (!timeoutConfig.AsyncEnabled)
            {
                _logger.LogWarning(
                    "Async consultation disabled for payment {PaymentRef}",
                    payment.Reference);

                if (updatePaymentStatus)
                {
                    payment.MarkAsRejected("Async consultation disabled");
                    await _paymentRepository.UpdateAsync(payment);
                }

                return PaymentConfirmationResultDto.Rejected(
                    payment.Reference,
                    "999",
                    "Async consultation disabled",
                    payment.PaymentStatus.ToString());
            }

            var stepDelaysSeconds = PaymentHelpers.ParseStepDelays(timeoutConfig.AsyncStepDelaysJson);
            var maxSteps = stepDelaysSeconds.Count - 1;

            _logger.LogInformation(
                "Launching asynchronous status consultation for {PaymentRef} with {MaxSteps} steps",
                payment.Reference,
                maxSteps);

            await _backgroundJobManager.EnqueueAsync(
                new PaymentStatusConsultationJobArgs
                {
                    PaymentId = payment.Id,
                    PaymentRef = payment.Reference,
                    FatouratiTxRef = payment.ExternalRef,
                    CurrentStep = 1,
                    MaxSteps = maxSteps,
                    StepDelaysSeconds = stepDelaysSeconds,
                    TimeoutConfig = timeoutConfig,
                    PaymentMethod = payment.PaymentMethod,
                    Pdv = pdv,
                    OriginalInput = input,
                    CreditorAllowsAnnulation = creditorAllowsAnnulation,
                    CreatedAt = DateTime.UtcNow
                },
                delay: TimeSpan.FromSeconds(stepDelaysSeconds[1])
            );

            if (updatePaymentStatus)
            {
                payment.MarkAsPending();
                await _paymentRepository.UpdateAsync(payment);
            }

            return PaymentConfirmationResultDto.Pending(
                payment.Reference,
                payment.PaymentStatus.ToString());
        }



        /// <summary>
        /// Handles the "Sinon" logic for Credit Cards (Non-annulable or failed annulation).
        /// Synchronous loop controlled strictly by the returned status.
        /// </summary>
        private async Task<PaymentConfirmationResultDto> LaunchSyncStatusConsultation(
            Payment.Payments.Payment payment,
            UpdatePaymentStatusDto input,
            PdvCompleteInfo pdv,
            bool creditorAllowsAnnulation,
            TimeoutConfigDto timeoutConfig)
        {
            var maxRetries = timeoutConfig.MaxSyncConsultationRetries;

            int currentAttempt = 0;
            bool keepRetrying = true;

            _logger.LogInformation($"Starting Synchronous Status Loop for {payment.Reference} (controlled by Status)");

            while (keepRetrying && currentAttempt < maxRetries)
            {
                currentAttempt++;

                // 1. Appeler l’API de consultation du statut auprès de Fatourati
                TransactionStatusResponseDto statusResponse;
                try
                {
                    statusResponse = await _fatouratiStatusClient.ConsultTransactionStatusAsync(
                       payment.ExternalRef,
                       payment.RefTxSysPmt);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error calling Fatourati status API");
                    continue;
                }

                _logger.LogInformation($"Sync Consultation {currentAttempt}: Status returned is {statusResponse.Statut}");

                switch (statusResponse.Statut)
                {
                    // Si réponse retourne le statut « Confirmé » : Mise à jour à l’état « PAID »
                    case TransactionStatus.REGLEE:
                        payment.MarkAsCompleted();
                        payment.UpdateSettlementDetails(statusResponse.CodeReconciliation, statusResponse.RefReglement);
                        await _paymentRepository.UpdateAsync(payment);
                        return PaymentConfirmationResultDto.Success(
                            payment.Reference,
                            "000",
                            "Transaction confirmée après consultation",
                            payment.PaymentStatus.ToString());

                    // Si réponse retourne le statut « Rejeté » (ou Annulé) : Appeler App2App et MAJ « Reversal »
                    case TransactionStatus.ANNULEE:
                        _logger.LogInformation("Status is Rejected/Cancelled. Triggering App2App Cancellation.");

                        // We return 'RequireMonetiqueCancellation' which tells the Controller/TPE 
                        // to perform the App2App cancellation logic.
                        payment.MarkAsRejected("Consultation returned Rejected after timeout - Reversal Required");
                        payment.UpdateSettlementDetails(statusResponse.CodeReconciliation, statusResponse.RefReglement);
                        await _paymentRepository.UpdateAsync(payment);

                        return PaymentConfirmationResultDto.RequireMonetiqueCancellation(
                            payment.Reference,
                            "Reversal",
                            "999",
                            $"Confirmation Rejeté, La transaction nécessite une annulation monétique.");

                    // Si réponse statut « Autorized » : Lancer en mode asynchrone
                    case TransactionStatus.AUTORISEE:
                        _logger.LogInformation("Status is AUTHORIZED. Stopping Sync Loop -> Switching to Async Step Mode.");
                        return await LaunchAsyncStatusConsultation(payment, input, pdv, creditorAllowsAnnulation, timeoutConfig);

                    // Si réponse statut « En attente de paiement » : Faire un nouveau retry.
                    case TransactionStatus.EN_ATTENTE_DE_PAIEMENT:
                        _logger.LogInformation("Status is PENDING (En attente). Retrying...");

                        if (currentAttempt < maxRetries)
                        {
                            // Loop continues automatically
                        }
                        else
                        {
                            // Safety Limit Reached:
                            // If we loop too long, we must eventually release the client 
                            // and switch to Async Mode to avoid HTTP Timeout.
                            _logger.LogWarning("Sync loop limit reached while status is still PENDING. Switching to Async.");
                            return await LaunchAsyncStatusConsultation(payment, input, pdv, creditorAllowsAnnulation, timeoutConfig);
                        }
                        break;

                    default:
                        _logger.LogWarning($"Unknown status {statusResponse.Statut}. Treating as Pending/Retry.");
                        break;
                }
            }

            // Fallback if loop finishes without return (Max retries reached on unknown errors)
            return await LaunchAsyncStatusConsultation(payment, input, pdv, creditorAllowsAnnulation, timeoutConfig);
        }
    }
}
