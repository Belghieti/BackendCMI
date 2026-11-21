using CMIBills.Payment.Entities.TimeoutConfigs;
using CMIBills.Payment.Enums.Payments;
using CMIBills.Payment.Services.Dtos.Grpc.Pdv;
using CMIBills.Payment.Services.Dtos.Payments;
using CMIBills.Payment.Services.Dtos.TimeoutConfigs;

namespace CMIBills.Payment.BackgroundJobs
{
    /// <summary>
    /// Background job arguments for asynchronous payment status consultation
    /// Implements the step-based retry mechanism as per specification
    /// </summary>
    public class PaymentStatusConsultationJobArgs
    {
        /// <summary>
        /// Payment entity ID
        /// </summary>
        public Guid PaymentId { get; set; }

        /// <summary>
        /// Payment reference (refTxSysPmt)
        /// </summary>
        public string PaymentRef { get; set; }

        /// <summary>
        /// Fatourati transaction reference (refTxFatourati)
        /// </summary>
        public string FatouratiTxRef { get; set; }

        /// <summary>
        /// Current step number (1-based)
        /// </summary>
        public int CurrentStep { get; set; }

        /// <summary>
        /// Maximum number of steps to execute
        /// </summary>
        public int MaxSteps { get; set; }

        public List<int> StepDelaysSeconds { get; set; }

        public TimeoutConfigDto TimeoutConfig { get; set; }

        /// <summary>
        /// Payment method type (affects handling logic)
        /// </summary>
        public string PaymentMethod { get; set; }

        /// <summary>
        /// PDV complete information
        /// </summary>
        public PdvCompleteInfo Pdv { get; set; }

        /// <summary>
        /// Original payment status update DTO from TPE
        /// </summary>
        public UpdatePaymentStatusDto OriginalInput { get; set; }

        /// <summary>
        /// Whether creditor allows annulation (for card payments)
        /// </summary>
        public bool CreditorAllowsAnnulation { get; set; }

        /// <summary>
        /// Whether creditor allows retry after timeout (for cash/check payments)
        /// </summary>
        public bool CreditorAllowsRetry { get; set; }

        /// <summary>
        /// Job creation timestamp
        /// </summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>
        /// Last consultation timestamp
        /// </summary>
        public DateTime? LastConsultationAt { get; set; }
    }
}