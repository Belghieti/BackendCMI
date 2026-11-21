using CMIBills.Payment.Services.Dtos.Grpc.Pdv;
using CMIBills.Payment.Services.Dtos.HttpCommunications.Fatourati;
using CMIBills.Payment.Services.Dtos.Payments;
using CMIBills.Payment.Services.Dtos.TimeoutConfigs;

namespace CMIBills.Payment.Services.PaymentProcessing
{
    /// <summary>
    /// Executes core payment operations (confirmation/annulation) without business logic.
    /// Used by both PaymentProcessingService and PaymentStatusHandler to avoid circular dependency.
    /// </summary>
    public interface IPaymentOperationExecutor
    {
        /// <summary>
        /// Executes SetConfirmation call to Fatourati and returns the raw response
        /// </summary>
        Task<PaymentConfirmationResultDto> ExecuteConfirmationAsync(
            Payment.Payments.Payment payment,
            UpdatePaymentStatusDto input,
            PdvCompleteInfo pdv,
            TimeoutConfigDto timeoutConfig);

        /// <summary>
        /// Executes SetAnnulation call to Fatourati and returns the raw response.
        /// <paramref name="launchConsultationOnFailure"/> is intended ONLY for the internal
        /// confirmation-timeout → annulation path. Explicit user-initiated cancellations
        /// (TPE / Backoffice / Aggregator) must keep the default <c>false</c>: the result
        /// is returned as-is without enqueuing a status-consultation background job.
        /// </summary>
        Task<PaymentConfirmationResultDto> ExecuteAnnulationAsync(
            Payment.Payments.Payment payment,
            UpdatePaymentStatusDto input,
            PdvCompleteInfo pdv,
            TimeoutConfigDto timeoutConfig,
            bool launchConsultationOnFailure = false);

        /// <summary>
        /// Launches async status consultation (background job) to determine final payment state.
        /// Used when annulation times out and we need to check if Fatourati processed it.
        /// </summary>
        Task<PaymentConfirmationResultDto> LaunchAsyncStatusConsultationAsync(
            Payment.Payments.Payment payment,
            UpdatePaymentStatusDto input,
            PdvCompleteInfo pdv,
            TimeoutConfigDto timeoutConfig);

    }
}
