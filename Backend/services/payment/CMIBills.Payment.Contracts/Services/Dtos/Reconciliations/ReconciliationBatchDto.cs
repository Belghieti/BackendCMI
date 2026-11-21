using System;

namespace CMIBills.Payment.Services.Dtos.Reconciliations
{
    /// <summary>
    /// Batch summary (without items) returned by the paged listing
    /// GET /api/payment/reconciliation.
    /// </summary>
    /// <remarks>
    /// Deliberately NOT an <c>EntityDto&lt;Guid&gt;</c>: that would serialize the key as "id",
    /// while the submit ack and the report both call it "batchId". One name for one thing.
    /// </remarks>
    public class ReconciliationBatchDto
    {
        public Guid BatchId { get; set; }

        public DateTime ReceivedAt { get; set; }

        public DateOnly? BusinessDate { get; set; }

        public string? ClientBatchRef { get; set; }

        /// <summary>
        /// Batch state. Typed as string so it is always serialized by name,
        /// independently of the global JSON enum configuration.
        /// </summary>
        public string State { get; set; }

        public int Total { get; set; }

        public int Processed { get; set; }

        public int Accepted { get; set; }

        public int Rejected { get; set; }

        public DateTime? StartedAt { get; set; }

        public DateTime? CompletedAt { get; set; }
    }
}
