using CMIBills.Payment.Enums.Payments;
using CMIBills.Payment.Services.Dtos.Grpc.Pdv;
using CMIBills.Payment.Services.Dtos.Payments;
using CMIBills.Payment.Services.Dtos.TimeoutConfigs;

namespace CMIBills.Payment.BackgroundJobs.Payments
{
    public class PaymentRetryJobArgs
    {
        public Guid PaymentId { get; set; }
        public string PaymentRef { get; set; }
        public UpdatePaymentStatusDto PaymentStatusObject { get; set; }
        public PaymentOperationType OperationType { get; set; }
        public int RetryCount { get; set; }
        public DateTime CreatedAt { get; set; }
        public PdvCompleteInfo Pdv { get; set; }
        public int MaxRetries { get; set; }
        public int RetryDelaySeconds { get; set; }

        public TimeoutConfigDto TimeoutConfig { get; set; }

        // NEW FLAG
        public bool CallAnnulationAfterAllFailures { get; set; }
        public bool LaunchAsyncConsultationAfterFailure { get; set; }
        public bool CreditorAllowsRetry { get; set; }
        public bool CreditorAllowsAnnulation { get; set; }
    }
}
