using CMIBills.Payment.BackgroundJobs.Payments;
using CMIBills.Payment.Services.Dtos.Payments;

namespace CMIBills.Payment.Services.PaymentProcessing
{
    public interface IPaymentRetryService
    {
        Task<PaymentConfirmationResultDto> ExecuteRetriesAsync(PaymentRetryJobArgs args);
    }
}
