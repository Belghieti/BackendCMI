using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Dynamic.Core;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;
using CMIBills.Payment.Data;

namespace CMIBills.Payment.Receipts
{
    public abstract class EfCoreReceiptRepositoryBase : EfCoreRepository<PaymentDbContext, Receipt, Guid>
    {
        public EfCoreReceiptRepositoryBase(IDbContextProvider<PaymentDbContext> dbContextProvider)
            : base(dbContextProvider)
        {

        }

        public virtual async Task<List<Receipt>> GetListAsync(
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
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter((await GetQueryableAsync()), filterText, transactionId, receiptNumber, template, data, format, printedAtMin, printedAtMax, reprintedAtMin, reprintedAtMax, isPrinted, reprintCountMin, reprintCountMax, qrCode, digitalCopy, emailSent, smsSent);
            query = query.OrderBy(string.IsNullOrWhiteSpace(sorting) ? ReceiptConsts.GetDefaultSorting(false) : sorting);
            return await query.PageBy(skipCount, maxResultCount).ToListAsync(cancellationToken);
        }

        public virtual async Task<long> GetCountAsync(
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
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter((await GetDbSetAsync()), filterText, transactionId, receiptNumber, template, data, format, printedAtMin, printedAtMax, reprintedAtMin, reprintedAtMax, isPrinted, reprintCountMin, reprintCountMax, qrCode, digitalCopy, emailSent, smsSent);
            return await query.LongCountAsync(GetCancellationToken(cancellationToken));
        }

        protected virtual IQueryable<Receipt> ApplyFilter(
            IQueryable<Receipt> query,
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
            bool? smsSent = null)
        {
            return query
                    .WhereIf(!string.IsNullOrWhiteSpace(filterText), e => e.ReceiptNumber!.Contains(filterText!) || e.Template!.Contains(filterText!) || e.Data!.Contains(filterText!) || e.Format!.Contains(filterText!) || e.QrCode!.Contains(filterText!) || e.DigitalCopy!.Contains(filterText!))
                    .WhereIf(transactionId.HasValue, e => e.TransactionId == transactionId)
                    .WhereIf(!string.IsNullOrWhiteSpace(receiptNumber), e => e.ReceiptNumber.Contains(receiptNumber))
                    .WhereIf(!string.IsNullOrWhiteSpace(template), e => e.Template.Contains(template))
                    .WhereIf(!string.IsNullOrWhiteSpace(data), e => e.Data.Contains(data))
                    .WhereIf(!string.IsNullOrWhiteSpace(format), e => e.Format.Contains(format))
                    .WhereIf(printedAtMin.HasValue, e => e.PrintedAt >= printedAtMin!.Value)
                    .WhereIf(printedAtMax.HasValue, e => e.PrintedAt <= printedAtMax!.Value)
                    .WhereIf(reprintedAtMin.HasValue, e => e.ReprintedAt >= reprintedAtMin!.Value)
                    .WhereIf(reprintedAtMax.HasValue, e => e.ReprintedAt <= reprintedAtMax!.Value)
                    .WhereIf(isPrinted.HasValue, e => e.IsPrinted == isPrinted)
                    .WhereIf(reprintCountMin.HasValue, e => e.ReprintCount >= reprintCountMin!.Value)
                    .WhereIf(reprintCountMax.HasValue, e => e.ReprintCount <= reprintCountMax!.Value)
                    .WhereIf(!string.IsNullOrWhiteSpace(qrCode), e => e.QrCode.Contains(qrCode))
                    .WhereIf(!string.IsNullOrWhiteSpace(digitalCopy), e => e.DigitalCopy.Contains(digitalCopy))
                    .WhereIf(emailSent.HasValue, e => e.EmailSent == emailSent)
                    .WhereIf(smsSent.HasValue, e => e.SmsSent == smsSent);
        }
    }
}