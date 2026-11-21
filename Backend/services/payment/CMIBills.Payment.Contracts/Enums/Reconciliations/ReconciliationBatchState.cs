using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.Payment.Enums.Reconciliations
{
    /// <summary>
    /// Lifecycle of a reconciliation batch (a "remise" received from CMI).
    /// </summary>
    public enum ReconciliationBatchState
    {
        /// <summary>Persisted, waiting to be picked up by the background job.</summary>
        Pending = 0,

        /// <summary>The background job is processing the items.</summary>
        Processing = 1,

        /// <summary>Every item was applied successfully.</summary>
        Completed = 2,

        /// <summary>Processing finished, but at least one item was rejected (partial success).</summary>
        CompletedWithRejects = 3,

        /// <summary>Processing could not be carried out (infrastructure/unexpected failure).</summary>
        Failed = 4
    }
}
