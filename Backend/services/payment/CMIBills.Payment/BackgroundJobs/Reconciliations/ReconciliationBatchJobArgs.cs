using System;

namespace CMIBills.Payment.BackgroundJobs.Reconciliations
{
    /// <summary>
    /// Arguments of the reconciliation batch job. Deliberately minimal: only the identity of the
    /// batch travels through the queue, the elements themselves are read back from the database.
    /// Serializing up to 1000 elements into the job payload would be both wasteful and a second
    /// source of truth.
    /// </summary>
    public class ReconciliationBatchJobArgs
    {
        public Guid BatchId { get; set; }

        /// <summary>
        /// Tenant the remise was received under. Captured at enqueue time and restored by the job,
        /// which otherwise would run in the host context and fail to see the tenant's payments.
        /// </summary>
        public Guid? TenantId { get; set; }
    }
}
