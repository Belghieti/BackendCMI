using CMIBills.Payment.Services.Dtos.Grpc.Biller;
using CMIBills.Payment.Services.Dtos.Grpc.Operator;
using CMIBills.Payment.Services.Dtos.Grpc.Pdv;
using CMIBills.Payment.Services.Dtos.HttpCommunications.Notifications;
using CMIBills.Payment.Services.Dtos.Payments;

namespace CMIBills.Payment.Helpers
{
    public static class NotificationPayloadMapper
    {
        public static MethodSelectDto ToMethodSelectDto(
            InitiatePaymentDto input,
            CMIBills.Payment.Payments.Payment payment,
            PdvCompleteInfo pdvInfo,
            OperatorCompleteInfo operatorInfo,
            BillerCompleteInfo billerInfo)
        {
            var feeAmount = 0m;
            
            return new MethodSelectDto
            {
                // Existing mappings
                TransactionRef = payment.TransactionRef,
                TotalAmount = payment.TotalAmount,
                Currency = payment.Currency,
                PaymentRef = payment.Reference,
                
                // New mappings
                OrderId = input.OrderId,
                BillerCode = input.CreancierId,
                StoreCode = input.Store,
                FeeAmount = feeAmount,
                TotalAmountWithFees = payment.TotalAmount + feeAmount,
                OperatorName = operatorInfo?.ActorName,
                ServiceIdentifier = $"{input.CreancierId}-{input.Store}",
                PdvCode = pdvInfo?.ActorCode,
                BillerName = billerInfo?.ActorName,
                CashierId = input.CashierId
            };
        }
    }
}