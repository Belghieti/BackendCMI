using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.Payment.Services.Dtos.Refunds
{
    /// <summary>
    /// Result returned by POST /api/payment/refunds/notify.
    /// Wire contract frozen with CMI: do not add, rename or remove any field.
    /// </summary>
    public class RefundNotificationResultDto
    {
        /// <summary>
        /// Reference of the refund record that was created (or replayed).
        /// </summary>
        public string RefundReference { get; set; }

        /// <summary>
        /// Resulting refund status. Typed as string so it is always serialized by name,
        /// independently of the global JSON enum configuration.
        /// </summary>
        public string RefundStatus { get; set; }

        /// <summary>
        /// Payment status after the notification has been recorded. Only a successful refund
        /// moves the payment to "Refunded"; any other outcome leaves it untouched.
        /// </summary>
        public string PaymentStatus { get; set; }
    }
}
