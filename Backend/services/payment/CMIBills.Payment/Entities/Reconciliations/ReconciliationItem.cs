using CMIBills.Payment.Enums.Payments;
using CMIBills.Payment.Reconciliations;
using System;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace CMIBills.Payment.Entities.Reconciliations
{
    /// <summary>
    /// One element of a remise, together with the outcome of applying it.
    /// </summary>
    /// <remarks>
    /// Modelled as its own aggregate root so that each element can be applied in an isolated
    /// unit of work. See <see cref="ReconciliationBatch"/>.
    /// </remarks>
    public class ReconciliationItem : FullAuditedAggregateRoot<Guid>, IMultiTenant
    {
        public virtual Guid? TenantId { get; set; }

        public virtual Guid BatchId { get; private set; }

        /// <summary>The matching key used to locate the payment.</summary>
        public virtual string FatouratiTransactionNumber { get; private set; }

        /// <summary>Raw status as submitted by CMI, kept verbatim for auditability.</summary>
        public virtual string StatutTx { get; private set; }

        public virtual string? Reason { get; private set; }

        public virtual decimal? Amount { get; private set; }

        public virtual DateTime? TransactionDate { get; private set; }

        public virtual string? PaymentSystemTransactionNumber { get; private set; }

        /// <summary>Serialized extra data (JSON), same treatment as Refund.Metadata.</summary>
        public virtual string? ExtraData { get; private set; }

        public virtual bool Accepted { get; private set; }

        /// <summary>
        /// Payment status before the change. Stored as the internal enum: the display label CMI
        /// reads is produced at report time, so the database keeps the unambiguous truth.
        /// </summary>
        public virtual PaymentStatus? PreviousStatus { get; private set; }

        public virtual PaymentStatus? NewStatus { get; private set; }

        public virtual string? ErrorMessage { get; private set; }

        /// <summary>
        /// When the element reached a FINAL outcome (applied, or rejected for good). Null means
        /// "not settled yet": this is what makes the batch re-runnable without double-applying, and
        /// what keeps a transient failure retryable instead of silently discarding the instruction.
        /// </summary>
        public virtual DateTime? ProcessedAt { get; private set; }

        /// <summary>
        /// How many times we have tried to apply this element. Bounded by
        /// <see cref="ReconciliationConsts.MaxItemAttempts"/> so a poison element cannot loop.
        /// </summary>
        public virtual int Attempts { get; private set; }

        private ReconciliationItem()
        {
        }

        public ReconciliationItem(
            Guid id,
            Guid batchId,
            string fatouratiTransactionNumber,
            string statutTx,
            string? reason = null,
            decimal? amount = null,
            DateTime? transactionDate = null,
            string? paymentSystemTransactionNumber = null,
            string? extraData = null
        ) : base(id)
        {
            BatchId = batchId;
            // Not-null only, deliberately not not-whitespace: this entity is an inbox record whose
            // job is to keep verbatim what CMI submitted. A present-but-blank value is not a
            // structural defect, it simply never matches a payment and is rejected per element
            // while the rest of the remise carries on - which beats 500-ing the whole remise.
            FatouratiTransactionNumber = Check.NotNull(fatouratiTransactionNumber, nameof(fatouratiTransactionNumber));
            StatutTx = Check.NotNull(statutTx, nameof(statutTx));
            Reason = reason;
            Amount = amount;
            TransactionDate = transactionDate;
            PaymentSystemTransactionNumber = paymentSystemTransactionNumber;
            ExtraData = extraData;
            Accepted = false;
        }

        /// <summary>The element was applied to the payment.</summary>
        public void MarkAccepted(PaymentStatus? previousStatus, PaymentStatus newStatus, DateTime processedAt)
        {
            Attempts++;
            Accepted = true;
            PreviousStatus = previousStatus;
            NewStatus = newStatus;
            ErrorMessage = null;
            ProcessedAt = processedAt;
        }

        /// <summary>
        /// The element was rejected for a reason that will never resolve itself (no such payment,
        /// unknown statutTx, invalid data). The batch keeps going: a rejected element never aborts it.
        /// </summary>
        public void MarkRejected(string errorMessage, DateTime processedAt, PaymentStatus? previousStatus = null)
        {
            Attempts++;
            Accepted = false;
            PreviousStatus = previousStatus;
            NewStatus = null;
            // Truncated rather than validated: this runs on the rejection path, which must never
            // itself throw and take the batch down.
            ErrorMessage = Truncate(errorMessage, ReconciliationConsts.ErrorMessageMaxLength);
            ProcessedAt = processedAt;
        }

        /// <summary>
        /// Records a failed attempt that blew up rather than being cleanly rejected.
        /// </summary>
        /// <remarks>
        /// A transient failure (lost concurrency race, lock timeout, dropped connection) leaves
        /// <see cref="ProcessedAt"/> NULL so the element stays retryable - a 50ms lock conflict must
        /// never permanently discard a reconciliation instruction, nor be reported to CMI as a
        /// rejection. Once the attempt cap is reached it is rejected for good so a poison element
        /// cannot loop forever.
        /// </remarks>
        /// <returns>true when the element is now final (rejected); false when it stays retryable.</returns>
        public bool RecordFailedAttempt(string errorMessage, bool isTransient, int maxAttempts, DateTime now)
        {
            Attempts++;
            Accepted = false;
            NewStatus = null;
            ErrorMessage = Truncate(errorMessage, ReconciliationConsts.ErrorMessageMaxLength);

            if (!isTransient || Attempts >= maxAttempts)
            {
                ProcessedAt = now;
                return true;
            }

            return false;
        }

        /// <summary>
        /// Whether one more failed attempt would exhaust the cap. Lets the caller pick the right
        /// message ("will be retried" vs "gave up") without duplicating the cap policy, and without
        /// having to call two methods that would each count an attempt.
        /// </summary>
        public bool WouldExhaustAttempts(int maxAttempts)
        {
            return Attempts + 1 >= maxAttempts;
        }

        private static string? Truncate(string? value, int maxLength)
        {
            if (string.IsNullOrEmpty(value)) return value;
            return value.Length <= maxLength ? value : value.Substring(0, maxLength);
        }
    }
}
