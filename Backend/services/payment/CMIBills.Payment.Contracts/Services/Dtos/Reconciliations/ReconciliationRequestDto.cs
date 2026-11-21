using CMIBills.Payment.Reconciliations;
using CMIBills.Payment.Services.Dtos.Notifications;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace CMIBills.Payment.Services.Dtos.Reconciliations
{
    /// <summary>
    /// Body of POST /api/payment/reconciliation - a "remise" sent by CMI.
    /// Wire contract frozen with CMI: do not add, rename or remove any field.
    /// </summary>
    /// <remarks>
    /// Note that neither the batch id nor the reception timestamp are accepted from the caller:
    /// both are generated on our side.
    /// </remarks>
    public class ReconciliationRequestDto
    {
        /// <summary>
        /// Optional business date of the remise.
        /// </summary>
        /// <remarks>
        /// Bound as a calendar day, not an instant: an offset-bearing value such as
        /// "2026-07-16T00:30:00+02:00" keeps the day CMI wrote instead of being converted to server
        /// local time and slipping to the 15th. See <see cref="CalendarDateJsonConverter"/>.
        /// </remarks>
        [JsonConverter(typeof(CalendarDateJsonConverter))]
        public DateTime? BusinessDate { get; set; }

        /// <summary>
        /// Optional CMI remise reference. Stored for traceability only; it is never used as a key.
        /// </summary>
        public string? ClientBatchRef { get; set; }

        /// <summary>
        /// The elements to reconcile. Required, from 1 to 1000 entries.
        /// </summary>
        [Required]
        [MinLength(ReconciliationConsts.MinItemsPerBatch)]
        [MaxLength(ReconciliationConsts.MaxItemsPerBatch)]
        public List<NotificationElementDto> Items { get; set; }
    }
}
