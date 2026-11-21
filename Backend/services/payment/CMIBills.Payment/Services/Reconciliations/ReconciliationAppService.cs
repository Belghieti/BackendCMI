using CMIBills.Payment.BackgroundJobs.Reconciliations;
using CMIBills.Payment.Data.Reconciliations;
using CMIBills.Payment.Entities.Reconciliations;
using CMIBills.Payment.Helpers;
using CMIBills.Payment.Reconciliations;
using CMIBills.Payment.Services.Dtos.Notifications;
using CMIBills.Payment.Services.Dtos.Reconciliations;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.BackgroundJobs;

namespace CMIBills.Payment.Services.Reconciliations
{
    /// <summary>
    /// Reconciliation of a CMI remise. Stand-alone feature: this is NOT a refund flow and it is
    /// allowed to move a payment to ANY status.
    /// </summary>
    /// <remarks>
    /// Exposed through <see cref="Controllers.ReconciliationController"/> only, hence
    /// <c>[RemoteService(false)]</c>: the frozen routes are declared on the controller and no
    /// dynamic API is generated for this service.
    /// </remarks>
    [RemoteService(false)]
    [IgnoreAntiforgeryToken]
    public class ReconciliationAppService : PaymentAppService, IReconciliationAppService
    {
        private readonly IReconciliationBatchRepository _batchRepository;
        private readonly IReconciliationItemRepository _itemRepository;
        private readonly IBackgroundJobManager _backgroundJobManager;

        public ReconciliationAppService(
            IReconciliationBatchRepository batchRepository,
            IReconciliationItemRepository itemRepository,
            IBackgroundJobManager backgroundJobManager)
        {
            _batchRepository = batchRepository;
            _itemRepository = itemRepository;
            _backgroundJobManager = backgroundJobManager;
        }

        public async Task<ReconciliationAcceptedResultDto> SubmitAsync(ReconciliationRequestDto input)
        {
            var items = input.Items;

            if (items == null || items.Count < ReconciliationConsts.MinItemsPerBatch)
            {
                throw new BusinessException(
                    ReconciliationDomainErrorCodes.ItemsRequired,
                    L["Exception:Reconciliation:ItemsRequired"]);
            }

            if (items.Count > ReconciliationConsts.MaxItemsPerBatch)
            {
                throw new BusinessException(
                    ReconciliationDomainErrorCodes.ItemsLimitExceeded,
                    L["Exception:Reconciliation:ItemsLimitExceeded", ReconciliationConsts.MaxItemsPerBatch, items.Count]);
            }

            // BatchId and ReceivedAt are ours: they are never taken from the request.
            var batchId = GuidGenerator.Create();
            var receivedAt = NotificationTimeHelper.NowUtc(Clock);

            var batch = new ReconciliationBatch(
                batchId,
                receivedAt: receivedAt,
                total: items.Count,
                // A business date is a calendar day, not an instant: kept verbatim, never
                // time-zone converted, or a "2026-07-15T00:00:00Z" would file the remise under
                // the 14th on a negative-offset server.
                businessDate: NotificationTimeHelper.ToStorageDate(input.BusinessDate),
                clientBatchRef: input.ClientBatchRef);

            await _batchRepository.InsertAsync(batch);

            var entities = items.Select(item => new ReconciliationItem(
                GuidGenerator.Create(),
                batchId,
                fatouratiTransactionNumber: item.FatouratiTransactionNumber,
                statutTx: item.StatutTx,
                reason: item.Reason,
                amount: item.Amount,
                // Normalized at the ingest boundary: a "...Z" instant from CMI must not reach the
                // entity carrying a Kind the "timestamp without time zone" column disagrees with,
                // nor silently mix frames with the values we write from Clock.
                transactionDate: NotificationTimeHelper.ToStorageUtc(item.TransactionDate),
                paymentSystemTransactionNumber: item.PaymentSystemTransactionNumber,
                extraData: RefundHelper.SerializeMetadata(item.ExtraData))).ToList();

            await _itemRepository.InsertManyAsync(entities);

            // Queue and return: a large remise must never be processed inline.
            var jobArgs = new ReconciliationBatchJobArgs
            {
                BatchId = batchId,
                TenantId = CurrentTenant.Id
            };

            // The job is queued only once the remise is committed. Queuing it inline would race the
            // worker: the queue is not part of our transaction, so a worker could pick the batch up
            // before the insert is visible and find nothing.
            if (CurrentUnitOfWork != null)
            {
                CurrentUnitOfWork.OnCompleted(async () => await _backgroundJobManager.EnqueueAsync(jobArgs));
            }
            else
            {
                await _backgroundJobManager.EnqueueAsync(jobArgs);
            }

            return new ReconciliationAcceptedResultDto
            {
                BatchId = batchId,
                // Re-marked Utc so it serializes as "...Z", which is what the published contract says.
                ReceivedAt = NotificationTimeHelper.ToWireUtc(receivedAt),
                TotalReceived = items.Count,
                ReportUrl = $"/api/payment/reconciliation/{batchId}"
            };
        }

        public async Task<ReconciliationReportDto> GetReportAsync(Guid batchId)
        {
            var batch = await _batchRepository.FindAsync(batchId);

            if (batch == null)
            {
                throw new BusinessException(
                    ReconciliationDomainErrorCodes.BatchNotFound,
                    L["Exception:Reconciliation:BatchNotFound", batchId]);
            }

            var items = await _itemRepository.GetListByBatchAsync(batchId);

            return new ReconciliationReportDto
            {
                BatchId = batch.Id,
                // The columns are "timestamp without time zone" so these come back Kind=Unspecified;
                // re-marking them Utc is what puts the "Z" back on the wire.
                ReceivedAt = NotificationTimeHelper.ToWireUtc(batch.ReceivedAt),
                BusinessDate = ToDateOnly(batch.BusinessDate),
                ClientBatchRef = batch.ClientBatchRef,
                State = batch.State.ToString(),
                Total = batch.Total,
                Processed = batch.Processed,
                Accepted = batch.Accepted,
                Rejected = batch.Rejected,
                StartedAt = NotificationTimeHelper.ToWireUtc(batch.StartedAt),
                CompletedAt = NotificationTimeHelper.ToWireUtc(batch.CompletedAt),
                Items = items.Select(item => new ReconciliationReportItemDto
                {
                    FatouratiTransactionNumber = item.FatouratiTransactionNumber,
                    Accepted = item.Accepted,
                    // Raw stored status value (enum name = the string persisted on Payment), returned
                    // to CMI directly per the agreed 1:1 mapping. Null for rejected items.
                    PreviousStatus = item.PreviousStatus?.ToString(),
                    NewStatus = item.NewStatus?.ToString(),
                    ErrorMessage = item.ErrorMessage
                }).ToList()
            };
        }

        public async Task<PagedResultDto<ReconciliationBatchDto>> GetBatchesAsync(GetReconciliationBatchesInput input)
        {
            var totalCount = await _batchRepository.GetCountAsync(input.BusinessDate, input.State);

            var batches = await _batchRepository.GetListAsync(
                input.BusinessDate,
                input.State,
                input.Sorting,
                input.MaxResultCount,
                input.SkipCount);

            return new PagedResultDto<ReconciliationBatchDto>
            {
                TotalCount = totalCount,
                Items = batches.Select(batch => new ReconciliationBatchDto
                {
                    // "batchId", not "id": the ack and the report both call it batchId, so the
                    // listing must not be the odd one out.
                    BatchId = batch.Id,
                    ReceivedAt = NotificationTimeHelper.ToWireUtc(batch.ReceivedAt),
                    BusinessDate = ToDateOnly(batch.BusinessDate),
                    ClientBatchRef = batch.ClientBatchRef,
                    State = batch.State.ToString(),
                    Total = batch.Total,
                    Processed = batch.Processed,
                    Accepted = batch.Accepted,
                    Rejected = batch.Rejected,
                    StartedAt = NotificationTimeHelper.ToWireUtc(batch.StartedAt),
                    CompletedAt = NotificationTimeHelper.ToWireUtc(batch.CompletedAt)
                }).ToList()
            };
        }

        private static DateOnly? ToDateOnly(DateTime? value)
        {
            return value.HasValue ? DateOnly.FromDateTime(value.Value) : null;
        }
    }
}
