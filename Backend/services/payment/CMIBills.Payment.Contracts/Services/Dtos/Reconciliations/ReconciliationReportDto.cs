using System;
using System.Collections.Generic;

namespace CMIBills.Payment.Services.Dtos.Reconciliations
{
    /// <summary>
    /// Result returned by GET /api/payment/reconciliation/{batchId}.
    /// Wire contract frozen with CMI: do not add, rename or remove any field.
    /// </summary>
    public class ReconciliationReportDto
    {
        public Guid BatchId { get; set; }

        public DateTime ReceivedAt { get; set; }

        /// <summary>
        /// Business date of the remise, rendered as a plain date ("2026-07-15").
        /// </summary>
        public DateOnly? BusinessDate { get; set; }

        /// <summary>CMI remise reference, echoed back for traceability.</summary>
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

        public List<ReconciliationReportItemDto> Items { get; set; } = new();
    }
}
