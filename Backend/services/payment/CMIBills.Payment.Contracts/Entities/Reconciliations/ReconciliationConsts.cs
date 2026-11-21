namespace CMIBills.Payment.Reconciliations
{
    public static class ReconciliationConsts
    {
        private const string DefaultSorting = "{0}ReceivedAt desc";

        public static string GetDefaultSorting(bool withEntityName)
        {
            return string.Format(DefaultSorting, withEntityName ? "ReconciliationBatch." : string.Empty);
        }

        /// <summary>Minimum number of elements accepted in a single remise.</summary>
        public const int MinItemsPerBatch = 1;

        /// <summary>Maximum number of elements accepted in a single remise.</summary>
        public const int MaxItemsPerBatch = 1000;

        /// <summary>
        /// Defensive cap on the rejection message we generate ourselves. Deliberately the only
        /// length limit here: the CMI-supplied fields are stored unbounded, exactly like the
        /// existing Payment.ExternalRef / Refund.FatouratiTransactionRef columns, so that no
        /// invented size limit can make us reject a legitimate remise.
        /// </summary>
        public const int ErrorMessageMaxLength = 512;

        /// <summary>
        /// How many times an element may be attempted before it is rejected for good. Only
        /// transient failures consume attempts; this is what stops a poison element from looping
        /// forever while still surviving a lock conflict or a dropped connection.
        /// </summary>
        public const int MaxItemAttempts = 3;

        /// <summary>
        /// Culture the report-facing strings are pinned to. The report is produced by a background
        /// job, which runs under the host culture, so without pinning CMI could get an English
        /// errorMessage next to a French previousStatus/newStatus label. French is CMI's own
        /// vocabulary and matches PaymentStatusLabelMapper.
        /// </summary>
        public const string ReportCulture = "fr";
    }
}
