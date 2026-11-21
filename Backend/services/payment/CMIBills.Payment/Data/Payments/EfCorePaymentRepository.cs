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
using CMIBills.Payment.Enums.Payments;

namespace CMIBills.Payment.Payments
{
    public abstract class EfCorePaymentRepositoryBase : EfCoreRepository<PaymentDbContext, Payment, Guid>
    {
        public EfCorePaymentRepositoryBase(IDbContextProvider<PaymentDbContext> dbContextProvider)
            : base(dbContextProvider)
        {

        }

        public virtual async Task DeleteAllAsync(
            string? filterText = null,
                        string? reference = null,
            string? externalRef = null,
            PaymentStatus? paymentStatus = null,
            decimal? totalAmountMin = null,
            decimal? totalAmountMax = null,
            string? currency = null,
            string? paymentMethod = null,
            string? paymentMode = null,
            string? failureReason = null,
            string? transactionRef = null,
            string? terminalRef = null,
            Guid? terminalId = null,
            Guid? transactionId = null,
            string? paymentChannel = null,
            string? operatorCode = null,
            string? pdvCode = null,
            CancellationToken cancellationToken = default)
        {

            var query = await GetQueryableAsync();

            query = ApplyFilter(query, filterText, reference, externalRef, paymentStatus, totalAmountMin, totalAmountMax, currency, paymentMethod, paymentMode, failureReason, transactionRef, terminalRef, terminalId, transactionId, paymentChannel, operatorCode, pdvCode);

            var ids = query.Select(x => x.Id);
            await DeleteManyAsync(ids, cancellationToken: GetCancellationToken(cancellationToken));
        }

        public virtual async Task<List<Payment>> GetListAsync(
            string? filterText = null,
            string? reference = null,
            string? externalRef = null,
            PaymentStatus? paymentStatus = null,
            decimal? totalAmountMin = null,
            decimal? totalAmountMax = null,
            string? currency = null,
            string? paymentMethod = null,
            string? paymentMode = null,
            string? failureReason = null,
            string? transactionRef = null,
            string? terminalRef = null,
            Guid? terminalId = null,
            Guid? transactionId = null,
            string? paymentChannel = null,
            string? operatorCode = null,
            string? sorting = null,
            int maxResultCount = int.MaxValue,
            int skipCount = 0,
            // Last on purpose — see IPaymentRepository.
            string? pdvCode = null,
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter((await GetQueryableAsync()), filterText, reference, externalRef, paymentStatus, totalAmountMin, totalAmountMax, currency, paymentMethod, paymentMode, failureReason, transactionRef, terminalRef, terminalId, transactionId, paymentChannel, operatorCode, pdvCode);
            query = query.OrderBy(CMIBills.Payment.Security.SortingSanitizer.Sanitize(sorting, PaymentConsts.GetDefaultSorting(false))); // F-22
            return await query.PageBy(skipCount, maxResultCount).ToListAsync(cancellationToken);
        }

        public virtual async Task<long> GetCountAsync(
            string? filterText = null,
            string? reference = null,
            string? externalRef = null,
            PaymentStatus? paymentStatus = null,
            decimal? totalAmountMin = null,
            decimal? totalAmountMax = null,
            string? currency = null,
            string? paymentMethod = null,
            string? paymentMode = null,
            string? failureReason = null,
            string? transactionRef = null,
            string? terminalRef = null,
            Guid? terminalId = null,
            Guid? transactionId = null,
            string? paymentChannel = null,
            string? operatorCode = null,
            string? pdvCode = null,
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter((await GetDbSetAsync()), filterText, reference, externalRef, paymentStatus, totalAmountMin, totalAmountMax, currency, paymentMethod, paymentMode, failureReason, transactionRef, terminalRef, terminalId, transactionId, paymentChannel, operatorCode, pdvCode);
            return await query.LongCountAsync(GetCancellationToken(cancellationToken));
        }

        protected virtual IQueryable<Payment> ApplyFilter(
        IQueryable<Payment> query,
        string? filterText = null,
        string? reference = null,
        string? externalRef = null,
        PaymentStatus? paymentStatus = null,
        decimal? totalAmountMin = null,
        decimal? totalAmountMax = null,
        string? currency = null,
        string? paymentMethod = null,
        string? paymentMode = null,
        string? failureReason = null,
        string? transactionRef = null,
        string? terminalRef = null,
        Guid? terminalId = null,
        Guid? transactionId = null,
        string? paymentChannel = null,
        string? operatorCode = null,
        string? pdvCode = null)
        {
            return query
                .WhereIf(!string.IsNullOrWhiteSpace(filterText),
                    e => e.Reference!.Contains(filterText!) ||
                         e.ExternalRef!.Contains(filterText!) ||
                         e.PaymentStatus.ToString().Contains(filterText!) ||
                         e.Currency!.Contains(filterText!) ||
                         e.PaymentMethod!.Contains(filterText!) ||
                         e.PaymentMode!.Contains(filterText!) ||
                         e.FailureReason!.Contains(filterText!) ||
                         e.TransactionRef!.Contains(filterText!) ||
                         e.TerminalRef!.Contains(filterText!) ||
                         e.PaymentChannel!.Contains(filterText!) ||
                         e.OperatorCode!.Contains(filterText!)
                )
                .WhereIf(!string.IsNullOrWhiteSpace(reference), e => e.Reference!.Contains(reference!))
                .WhereIf(!string.IsNullOrWhiteSpace(externalRef), e => e.ExternalRef!.Contains(externalRef!))
                .WhereIf(paymentStatus.HasValue, e => e.PaymentStatus == paymentStatus)
                .WhereIf(totalAmountMin.HasValue, e => e.TotalAmount >= totalAmountMin!.Value)
                .WhereIf(totalAmountMax.HasValue, e => e.TotalAmount <= totalAmountMax!.Value)
                .WhereIf(!string.IsNullOrWhiteSpace(currency), e => e.Currency!.Contains(currency!))
                .WhereIf(!string.IsNullOrWhiteSpace(paymentMethod), e => e.PaymentMethod!.Contains(paymentMethod!))
                .WhereIf(!string.IsNullOrWhiteSpace(paymentMode), e => e.PaymentMode!.Contains(paymentMode!))
                .WhereIf(!string.IsNullOrWhiteSpace(failureReason), e => e.FailureReason!.Contains(failureReason!))
                .WhereIf(!string.IsNullOrWhiteSpace(transactionRef), e => e.TransactionRef!.Contains(transactionRef!))
                .WhereIf(!string.IsNullOrWhiteSpace(terminalRef), e => e.TerminalRef!.Contains(terminalRef!))
                .WhereIf(terminalId.HasValue, e => e.TerminalId == terminalId)
                .WhereIf(transactionId.HasValue, e => e.TransactionId == transactionId)
                .WhereIf(!string.IsNullOrWhiteSpace(paymentChannel), e => e.PaymentChannel!.Contains(paymentChannel!))
                .WhereIf(!string.IsNullOrWhiteSpace(operatorCode), e => e.OperatorCode!.Contains(operatorCode!))
                // Exact, unlike the text filters above: a PDV code identifies one PDV.
                .WhereIf(!string.IsNullOrWhiteSpace(pdvCode), e => e.PdvCode == pdvCode);
        }

    }
}