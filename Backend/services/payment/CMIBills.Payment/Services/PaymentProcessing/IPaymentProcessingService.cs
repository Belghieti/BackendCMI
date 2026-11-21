using CMIBills.Payment.Entities.TimeoutConfigs;
using CMIBills.Payment.Enums.Payments;
using CMIBills.Payment.Services.Dtos.Grpc.Pdv;
using CMIBills.Payment.Services.Dtos.Payments;
using CMIBills.Payment.Services.Dtos.TimeoutConfigs;

namespace CMIBills.Payment.Services.PaymentProcessing
{
    public interface IPaymentProcessingService
    {
        Task<PaymentConfirmationResultDto> ProcessPaymentConfirmationAsync(Payment.Payments.Payment payment, UpdatePaymentStatusDto input);
        /// <summary>
        /// Processes a payment annulation request.
        /// <paramref name="launchConsultationOnFailure"/> should only be set to <c>true</c> for the
        /// internal confirmation-timeout flow. Explicit user-initiated cancellations
        /// (TPE / Backoffice / Aggregator) must keep the default <c>false</c>: the SetAnnulation
        /// outcome is returned as-is, with no background status consultation enqueued.
        /// </summary>
        Task<PaymentConfirmationResultDto> ProcessPaymentAnnulationAsync(
            Payment.Payments.Payment payment,
            UpdatePaymentStatusDto input,
            bool launchConsultationOnFailure = false);
        Task ConfirmMonetiqueCancellationAsync(ConfirmA2ACancellationRequest request);
    }
}
