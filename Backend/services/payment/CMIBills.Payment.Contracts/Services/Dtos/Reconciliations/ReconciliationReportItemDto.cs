using System;

namespace CMIBills.Payment.Services.Dtos.Reconciliations
{
    /// <summary>
    /// Per-element outcome inside a reconciliation report.
    /// Wire contract frozen with CMI: do not add, rename or remove any field.
    /// </summary>
    public class ReconciliationReportItemDto
    {
        /// <summary>The matching key that was submitted.</summary>
        public string FatouratiTransactionNumber { get; set; }

        /// <summary>Whether the element was applied (true) or rejected (false).</summary>
        public bool Accepted { get; set; }

        /// <summary>
        /// Display label of the payment status before the change (e.g. "Autorisée").
        /// Deliberately a label and not our internal enum name.
        /// </summary>
        public string? PreviousStatus { get; set; }

        /// <summary>
        /// Display label of the payment status after the change (e.g. "Réglée").
        /// Null when the element was rejected.
        /// </summary>
        public string? NewStatus { get; set; }

        /// <summary>Why the element was rejected. Null when accepted.</summary>
        public string? ErrorMessage { get; set; }
    }
}
