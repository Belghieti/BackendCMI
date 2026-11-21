using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace CMIBills.Payment.Receipts
{
    public partial interface IReceiptRepository : IRepository<Receipt, Guid>
    {
        Task<List<Receipt>> GetListAsync(
            string? filterText = null,
            Guid? transactionId = null,
            string? receiptNumber = null,
            string? template = null,
            string? data = null,
            string? format = null,
            DateTime? printedAtMin = null,
            DateTime? printedAtMax = null,
            DateTime? reprintedAtMin = null,
            DateTime? reprintedAtMax = null,
            bool? isPrinted = null,
            int? reprintCountMin = null,
            int? reprintCountMax = null,
            string? qrCode = null,
            string? digitalCopy = null,
            bool? emailSent = null,
            bool? smsSent = null,
            string? sorting = null,
            int maxResultCount = int.MaxValue,
            int skipCount = 0,
            CancellationToken cancellationToken = default
        );

        Task<long> GetCountAsync(
            string? filterText = null,
            Guid? transactionId = null,
            string? receiptNumber = null,
            string? template = null,
            string? data = null,
            string? format = null,
            DateTime? printedAtMin = null,
            DateTime? printedAtMax = null,
            DateTime? reprintedAtMin = null,
            DateTime? reprintedAtMax = null,
            bool? isPrinted = null,
            int? reprintCountMin = null,
            int? reprintCountMax = null,
            string? qrCode = null,
            string? digitalCopy = null,
            bool? emailSent = null,
            bool? smsSent = null,
            CancellationToken cancellationToken = default);
    }
}