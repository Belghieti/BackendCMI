using CMIBills.Payment.Services.Dtos.Refunds;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace CMIBills.Payment.Services.Dtos.Notifications
{
    /// <summary>
    /// Shared notification element exchanged with CMI. Both external flows carry exactly the
    /// same structure, so it is declared once here and reused by both:
    /// <list type="bullet">
    ///   <item>refund notify  - POST /api/payment/refunds/notify sends ONE element;</item>
    ///   <item>reconciliation - POST /api/payment/reconciliation sends a LIST of elements.</item>
    /// </list>
    /// The wire contract is frozen (agreed with CMI and published in the shared PDF spec):
    /// do not add, rename or remove any field.
    /// </summary>
    public class NotificationElementDto
    {
        /// <summary>
        /// Fatourati transaction reference. This is the matching key used to locate the payment.
        /// </summary>
        [Required]
        public string FatouratiTransactionNumber { get; set; }

        /// <summary>
        /// Transaction status as sent by CMI. The accepted vocabulary differs per flow
        /// (SUCCESS/COMPLETED/PENDING/FAILED/REJECTED for refunds,
        /// REGLEE/AUTORISEE/ANNULEE/REMBOURSEE/REJETEE for reconciliation).
        /// An unknown value is always rejected, never guessed.
        /// </summary>
        [Required]
        public string StatutTx { get; set; }

        /// <summary>
        /// Optional free-text reason. When supplied it is appended to the payment FailureReason.
        /// </summary>
        public string? Reason { get; set; }

        /// <summary>
        /// Optional transaction amount.
        /// </summary>
        public decimal? Amount { get; set; }

        /// <summary>
        /// Optional currency code (e.g. "504"). Used by the refund flow (persisted on the refund);
        /// carried but not acted upon by the reconciliation flow.
        /// </summary>
        public string? Currency { get; set; }

        /// <summary>
        /// Optional transaction date.
        /// </summary>
        public DateTime? TransactionDate { get; set; }

        /// <summary>
        /// Optional payment-system (internal CMI) transaction reference.
        /// </summary>
        public string? PaymentSystemTransactionNumber { get; set; }

        /// <summary>
        /// Optional additional key/value data.
        /// </summary>
        public List<ExtraDataDto>? ExtraData { get; set; }
    }
}
