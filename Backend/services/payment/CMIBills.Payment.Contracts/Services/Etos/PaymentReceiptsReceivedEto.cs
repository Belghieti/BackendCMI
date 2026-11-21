using System;
using Volo.Abp.EventBus;

namespace CMIBills.Payment.Services.Etos
{
    /// <summary>
    /// Raised after a payment confirmation has been processed, carrying the TPE-printed
    /// tickets (customer / merchant) to be persisted as Receipts out-of-band.
    /// Handled asynchronously through the distributed event bus (outbox) so that a
    /// receipt-persistence failure can never roll back the already-confirmed payment.
    /// </summary>
    [EventName("Payment.Receipts.Received")]
    public class PaymentReceiptsReceivedEto
    {
        public Guid PaymentId { get; set; }

        public string PaymentReference { get; set; }

        public string? TicketPorteur { get; set; }

        public string? TicketCommercant { get; set; }
    }
}
