using CMIBills.Payment.Data.Reconciliations;
using CMIBills.Payment.Entities.Reconciliations;
using CMIBills.Payment.Helpers;
using CMIBills.Payment.Localization;
using CMIBills.Payment.Payments;
using CMIBills.Payment.Reconciliations;
using Microsoft.Extensions.Localization;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.BackgroundJobs;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Localization;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace CMIBills.Payment.BackgroundJobs.Reconciliations
{
    /// <summary>
    /// Applies a CMI remise to the payments, out of the HTTP request.
    /// </summary>
    /// <remarks>
    /// Unit-of-work strategy - this is the correctness core of the feature:
    /// <list type="number">
    ///   <item>claiming the batch, each element, and closing the batch each run in their OWN unit of
    ///         work, always started with <c>requiresNew: true</c>;</item>
    ///   <item>an element that fails only rolls back its own unit of work. The batch keeps going:
    ///         partial success is the designed behaviour, a rejected element must never abort the
    ///         remise;</item>
    ///   <item>failures are classified. A transient one (lost concurrency race, lock timeout,
    ///         dropped connection) is retried within this run and never permanently discards the
    ///         instruction; a permanent one is rejected at once;</item>
    ///   <item>the batch counters are recomputed from the persisted elements when closing, never
    ///         incremented in memory, so a re-run cannot double-count;</item>
    ///   <item>elements already carrying a ProcessedAt are skipped, so a re-run cannot
    ///         double-apply.</item>
    /// </list>
    /// </remarks>
    public class ReconciliationBatchJob : AsyncBackgroundJob<ReconciliationBatchJobArgs>, ITransientDependency
    {
        private readonly IReconciliationBatchRepository _batchRepository;
        private readonly IReconciliationItemRepository _itemRepository;
        private readonly IPaymentRepository _paymentRepository;
        private readonly IUnitOfWorkManager _unitOfWorkManager;
        private readonly ICurrentTenant _currentTenant;
        private readonly IClock _clock;
        private readonly IStringLocalizer<PaymentResource> _localizer;

        private enum ItemOutcome
        {
            /// <summary>Reached a final outcome (applied, or cleanly rejected).</summary>
            Settled,

            /// <summary>Blew up in a way that will never resolve: reject it.</summary>
            PermanentFailure,

            /// <summary>Blew up in a way another attempt may get past.</summary>
            TransientFailure
        }

        public ReconciliationBatchJob(
            IReconciliationBatchRepository batchRepository,
            IReconciliationItemRepository itemRepository,
            IPaymentRepository paymentRepository,
            IUnitOfWorkManager unitOfWorkManager,
            ICurrentTenant currentTenant,
            IClock clock,
            IStringLocalizer<PaymentResource> localizer)
        {
            _batchRepository = batchRepository;
            _itemRepository = itemRepository;
            _paymentRepository = paymentRepository;
            _unitOfWorkManager = unitOfWorkManager;
            _currentTenant = currentTenant;
            _clock = clock;
            _localizer = localizer;
        }

        public override async Task ExecuteAsync(ReconciliationBatchJobArgs args)
        {
            if (args == null)
            {
                Logger.LogError("ReconciliationBatchJobArgs is null. Job aborted.");
                return;
            }

            // A background job runs under the host culture. Everything this job writes onto an
            // element ends up in the report CMI reads, so the culture is pinned rather than
            // inherited - otherwise an English errorMessage would sit next to a French
            // previousStatus/newStatus label in the same payload.
            using (_currentTenant.Change(args.TenantId))
            using (CultureHelper.Use(ReconciliationConsts.ReportCulture))
            {
                await ProcessBatchAsync(args.BatchId);
            }
        }

        private async Task ProcessBatchAsync(Guid batchId)
        {
            // Deliberately outside the try below: until the claim succeeds the batch is not ours,
            // and a failure here must never reach a catch that would mark it Failed - that batch may
            // be one another worker is actively processing. TryClaimBatchAsync never throws.
            if (!await TryClaimBatchAsync(batchId))
            {
                return;
            }

            // From here on we own the batch, so failing it is ours to do.
            List<Guid> itemIds;

            try
            {
                itemIds = await GetItemIdsAsync(batchId);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Reconciliation batch {BatchId} could not be started.", batchId);
                await TryCloseBatchAsync(batchId, failed: true);
                return;
            }

            Logger.LogInformation(
                "Reconciliation batch {BatchId}: processing {Count} element(s).", batchId, itemIds.Count);

            foreach (var itemId in itemIds)
            {
                // Each element is fully isolated: whatever happens to it, the loop goes on.
                await ApplyItemAsync(itemId);
            }

            // Transient failures left retryable are retried here, in this run. Leaving them for a
            // hypothetical later re-run would discard them in practice: a batch that closes is never
            // re-delivered, so "retry later" would mean "never".
            await RetryPendingItemsAsync(batchId);

            await TryCloseBatchAsync(batchId, failed: false);
        }

        /// <summary>
        /// Applies one element and records its outcome. Never throws.
        /// </summary>
        private async Task ApplyItemAsync(Guid itemId)
        {
            var outcome = await TryProcessItemAsync(itemId);

            if (outcome == ItemOutcome.Settled)
            {
                return;
            }

            await TryRecordItemFailureAsync(itemId, outcome == ItemOutcome.TransientFailure);
        }

        /// <summary>
        /// Extra passes over the elements that hit a transient failure and still have attempts left.
        /// </summary>
        private async Task RetryPendingItemsAsync(Guid batchId)
        {
            for (var pass = 1; pass < ReconciliationConsts.MaxItemAttempts; pass++)
            {
                List<Guid> retryable;

                try
                {
                    retryable = await GetRetryableIdsAsync(batchId);
                }
                catch (Exception ex)
                {
                    Logger.LogError(ex, "Could not list the retryable elements of batch {BatchId}.", batchId);
                    return;
                }

                if (retryable.Count == 0)
                {
                    return;
                }

                Logger.LogWarning(
                    "Reconciliation batch {BatchId}: retry pass {Pass} over {Count} element(s) that hit a transient failure.",
                    batchId, pass, retryable.Count);

                foreach (var itemId in retryable)
                {
                    await ApplyItemAsync(itemId);
                }
            }
        }

        /// <summary>
        /// Claims the batch. Only Pending -> Processing; the ConcurrencyStamp settles a race between
        /// two workers handed the same at-least-once delivery.
        /// </summary>
        /// <remarks>
        /// Never throws, by contract. A failed claim means the batch is not ours - possibly because
        /// another worker owns it right now - so the failure must die here rather than bubble up to
        /// a handler that would mark someone else's in-flight batch as Failed.
        /// </remarks>
        private async Task<bool> TryClaimBatchAsync(Guid batchId)
        {
            try
            {
                using var uow = _unitOfWorkManager.Begin(requiresNew: true, isTransactional: true);

                var batch = await _batchRepository.FindAsync(batchId);

                if (batch == null)
                {
                    Logger.LogError("Reconciliation batch {BatchId} not found. Job aborted.", batchId);
                    return false;
                }

                if (!batch.TryClaimForProcessing(NotificationTimeHelper.NowUtc(_clock)))
                {
                    Logger.LogWarning(
                        "Reconciliation batch {BatchId} is not claimable (state {State}); another worker owns it or it is already closed. Skipping.",
                        batchId, batch.State);
                    return false;
                }

                await _batchRepository.UpdateAsync(batch);
                await uow.CompleteAsync();
                return true;
            }
            catch (Exception ex)
            {
                // Any failure, transient or not: we did not claim it, so it is not ours to fail.
                // A lost ConcurrencyStamp race is the expected case (another worker owns it); an
                // unexpected error is logged loudly but still must not touch the batch's state.
                Logger.LogWarning(
                    ex,
                    "Reconciliation batch {BatchId}: could not be claimed ({Reason}). Leaving it untouched.",
                    batchId,
                    DbExceptionClassifier.IsTransient(ex) ? "another worker owns it" : "unexpected error");

                return false;
            }
        }

        private async Task<List<Guid>> GetItemIdsAsync(Guid batchId)
        {
            using var uow = _unitOfWorkManager.Begin(requiresNew: true, isTransactional: false);

            var itemIds = await _itemRepository.GetIdsByBatchAsync(batchId);

            await uow.CompleteAsync();
            return itemIds;
        }

        private async Task<List<Guid>> GetRetryableIdsAsync(Guid batchId)
        {
            using var uow = _unitOfWorkManager.Begin(requiresNew: true, isTransactional: false);

            var itemIds = await _itemRepository.GetRetryableIdsByBatchAsync(
                batchId, ReconciliationConsts.MaxItemAttempts);

            await uow.CompleteAsync();
            return itemIds;
        }

        /// <summary>
        /// Applies one element inside its own transaction. Returns how it went; on failure its unit
        /// of work has already been rolled back on its own and nothing else in the batch was touched.
        /// </summary>
        private async Task<ItemOutcome> TryProcessItemAsync(Guid itemId)
        {
            try
            {
                // Explicit block: the unit of work is disposed - and therefore rolled back, as it
                // was never completed - before the catch below runs.
                using (var uow = _unitOfWorkManager.Begin(requiresNew: true, isTransactional: true))
                {
                    await ProcessItemAsync(itemId);
                    await uow.CompleteAsync();
                }

                return ItemOutcome.Settled;
            }
            catch (Exception ex)
            {
                var transient = DbExceptionClassifier.IsTransient(ex);

                Logger.LogError(
                    ex,
                    "Reconciliation element {ItemId} failed ({Kind}). The batch continues.",
                    itemId,
                    transient ? "transient, will be retried" : "permanent, will be rejected");

                return transient ? ItemOutcome.TransientFailure : ItemOutcome.PermanentFailure;
            }
        }

        private async Task ProcessItemAsync(Guid itemId)
        {
            var item = await _itemRepository.FindAsync(itemId);

            if (item == null)
            {
                Logger.LogWarning("Reconciliation element {ItemId} not found. Skipping.", itemId);
                return;
            }

            // Idempotency: an element already settled is never applied twice.
            if (item.ProcessedAt != null)
            {
                return;
            }

            // An unknown status is rejected, never guessed.
            var newStatus = ReconciliationHelper.MapStatutTxToPaymentStatus(item.StatutTx);

            if (newStatus == null)
            {
                item.MarkRejected(
                    _localizer["Reconciliation:UnknownStatutTx", item.StatutTx],
                    NotificationTimeHelper.NowUtc(_clock));
                await _itemRepository.UpdateAsync(item);
                return;
            }

            var payment = await _paymentRepository.FindByFatouratiTransactionRefAsync(item.FatouratiTransactionNumber);

            if (payment == null)
            {
                item.MarkRejected(
                    _localizer["Reconciliation:PaymentNotFound", item.FatouratiTransactionNumber],
                    NotificationTimeHelper.NowUtc(_clock));
                await _itemRepository.UpdateAsync(item);
                return;
            }

            var previousStatus = payment.PaymentStatus;

            // Reconciliation is authoritative: it may move the payment to ANY status (last write
            // wins), so no transition guard is applied here.
            payment.ApplyReconciledStatus(newStatus.Value, item.Reason);
            await _paymentRepository.UpdateAsync(payment);

            item.MarkAccepted(previousStatus, newStatus.Value, NotificationTimeHelper.NowUtc(_clock));
            await _itemRepository.UpdateAsync(item);
        }

        /// <summary>
        /// Records, in a fresh unit of work, that an element blew up. A transient failure stays
        /// retryable (ProcessedAt left NULL) until the attempt cap; a permanent one is rejected.
        /// Best effort: if even this fails, the element stays unsettled and the batch closing logic
        /// counts it as rejected rather than losing it.
        /// </summary>
        private async Task TryRecordItemFailureAsync(Guid itemId, bool isTransient)
        {
            try
            {
                using var uow = _unitOfWorkManager.Begin(requiresNew: true, isTransactional: true);

                var item = await _itemRepository.FindAsync(itemId);

                if (item != null && item.ProcessedAt == null)
                {
                    // Message decided up front so this costs exactly one attempt: calling
                    // RecordFailedAttempt and then MarkRejected would count the same failure twice.
                    var givingUp = isTransient && item.WouldExhaustAttempts(ReconciliationConsts.MaxItemAttempts);

                    var message = !isTransient
                        ? _localizer["Reconciliation:UnexpectedError"]
                        : givingUp
                            ? _localizer["Reconciliation:GaveUpAfterAttempts", ReconciliationConsts.MaxItemAttempts]
                            : _localizer["Reconciliation:TransientError"];

                    item.RecordFailedAttempt(
                        message,
                        isTransient,
                        ReconciliationConsts.MaxItemAttempts,
                        NotificationTimeHelper.NowUtc(_clock));

                    await _itemRepository.UpdateAsync(item);
                }

                await uow.CompleteAsync();
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Could not record the outcome of reconciliation element {ItemId}.", itemId);
            }
        }

        /// <summary>
        /// Closes the batch, recomputing the counters from the persisted elements.
        /// </summary>
        private async Task TryCloseBatchAsync(Guid batchId, bool failed)
        {
            try
            {
                using var uow = _unitOfWorkManager.Begin(requiresNew: true, isTransactional: true);

                var batch = await _batchRepository.FindAsync(batchId);

                if (batch == null)
                {
                    return;
                }

                var (processed, accepted) = await _itemRepository.GetOutcomeCountsAsync(batchId);

                if (failed)
                {
                    batch.MarkAsFailed(processed, accepted, NotificationTimeHelper.NowUtc(_clock));
                }
                else
                {
                    batch.MarkAsCompleted(processed, accepted, NotificationTimeHelper.NowUtc(_clock));
                }

                await _batchRepository.UpdateAsync(batch);
                await uow.CompleteAsync();

                if (processed != batch.Total)
                {
                    Logger.LogError(
                        "Reconciliation batch {BatchId} closed as {State} with {Unsettled} element(s) that never reached a final outcome; they are reported as rejected.",
                        batchId, batch.State, batch.Total - processed);
                }

                Logger.LogInformation(
                    "Reconciliation batch {BatchId} closed as {State}: {Processed}/{Total} processed, {Accepted} accepted, {Rejected} rejected.",
                    batchId, batch.State, processed, batch.Total, accepted, batch.Rejected);
            }
            catch (Exception ex)
            {
                // A batch stuck in Processing is visible via GET /api/payment/reconciliation?state=Processing.
                Logger.LogError(
                    ex,
                    "Could not close reconciliation batch {BatchId}. It stays in Processing and needs an operational re-drive.",
                    batchId);
            }
        }
    }
}
