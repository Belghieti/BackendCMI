using CMIBills.Payment.BackgroundJobs;
using CMIBills.Payment.Services.Dtos.HttpCommunications.FatouratiStatus;

namespace CMIBills.Payment.Services.PaymentProcessing
{
    public interface IPaymentStatusHandler
    {
        Task<bool> HandleStatusResponseAsync(
            Payment.Payments.Payment payment,
            TransactionStatusResponseDto statusResponse,
            PaymentStatusConsultationJobArgs args);

        Task HandleMaxStepsReachedAsync(
            Payment.Payments.Payment payment,
            PaymentStatusConsultationJobArgs args);
    }
}
