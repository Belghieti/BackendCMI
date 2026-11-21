using CMIBills.Payment.Services.Dtos.Grpc.Pdv;
using CMIBills.Payment.Services.Dtos.Payments;
using CMIBills.Payment.Services.Dtos.TimeoutConfigs;

namespace CMIBills.Payment.Services.PaymentProcessing;

public interface IPaymentTimeoutHandler
{
    Task<PaymentConfirmationResultDto> HandleTimeoutAsync(
        Payment.Payments.Payment payment,
        UpdatePaymentStatusDto input,
        PdvCompleteInfo pdv,
        TimeoutConfigDto timeoutConfig);
}
