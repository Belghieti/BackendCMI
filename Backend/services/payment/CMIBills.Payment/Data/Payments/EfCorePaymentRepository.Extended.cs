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
    public class EfCorePaymentRepository : EfCorePaymentRepositoryBase, IPaymentRepository
    {
        public EfCorePaymentRepository(IDbContextProvider<PaymentDbContext> dbContextProvider)
            : base(dbContextProvider)
        {
        }

        public async Task<Payment> FindByReferenceAsync(string PaymentReference, CancellationToken cancellationToken = default)
        {
            var dbSet = await GetDbSetAsync();
            return await dbSet.FirstOrDefaultAsync(p => p.Reference == PaymentReference, GetCancellationToken(cancellationToken));
        }

        // New method to find payment by ExternalRef
        public async Task<Payment> FindByExternalRefAsync(string externalRef, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(externalRef))
                return null;

            var dbSet = await GetDbSetAsync();
            return await dbSet.FirstOrDefaultAsync(
                p => p.ExternalRef == externalRef,
                GetCancellationToken(cancellationToken)
            );
        }

        public async Task<Payment> FindByTokenRefAndTerminalAsync(
             string tokenRef,
             string terminalId,
             IReadOnlyCollection<Guid> callerTerminalIds = null,
             CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(tokenRef) || string.IsNullOrWhiteSpace(terminalId))
                return null;

            var dbSet = await GetDbSetAsync();

            var query = dbSet
                .Where(p => p.TransactionRef == tokenRef
                         && p.TerminalRef == terminalId
                         && p.PaymentStatus != PaymentStatus.Failed
                         && p.PaymentStatus != PaymentStatus.Canceled
                         && p.PaymentStatus != PaymentStatus.Completed
                         && p.PaymentStatus != PaymentStatus.PushedWaitingFatourati);

            // Narrow a shared terminal code to the caller's BOX - see the note on
            // FindForCancellationAsync. A code identifies a merchant now, not a phone.
            if (callerTerminalIds != null)
                query = ApplyTerminalScope(query, callerTerminalIds);

            return await query
                .OrderByDescending(p => p.CreationTime) // take the last one
                .FirstOrDefaultAsync(GetCancellationToken(cancellationToken));
        }


        public async Task<Payment> FindByBdvAndTerminalAsync(
            string pdvCode,
            string terminalId,
            IReadOnlyCollection<Guid> callerTerminalIds = null,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(pdvCode) || string.IsNullOrWhiteSpace(terminalId))
                return null;

            var dbSet = await GetDbSetAsync();

            var query = dbSet
                .Where(p => p.PdvCode == pdvCode
                         && p.TerminalRef == terminalId
                         && p.PaymentStatus != PaymentStatus.Failed
                         && p.PaymentStatus != PaymentStatus.Canceled
                         && p.PaymentStatus != PaymentStatus.Completed
                         && p.PaymentStatus != PaymentStatus.PushedWaitingFatourati);

            // Narrow a shared terminal code to the caller's BOX - see the note on
            // FindForCancellationAsync. A code identifies a merchant now, not a phone.
            if (callerTerminalIds != null)
                query = ApplyTerminalScope(query, callerTerminalIds);

            return await query
                .OrderBy(p => p.CreationTime)
                .FirstOrDefaultAsync(GetCancellationToken(cancellationToken));
        }


        public async Task<Payment> FindNextPendingByTerminalAsync(
            Guid terminalId,
            CancellationToken cancellationToken = default)
        {
            if (terminalId == Guid.Empty)
                return null;

            var dbSet = await GetDbSetAsync();

            return await dbSet
                .Where(p => p.TerminalId == terminalId
                         && p.PaymentStatus != PaymentStatus.Failed
                         && p.PaymentStatus != PaymentStatus.Canceled
                         && p.PaymentStatus != PaymentStatus.Completed
                         && p.PaymentStatus != PaymentStatus.PushedWaitingFatourati)
                .OrderBy(p => p.CreationTime)
                .FirstOrDefaultAsync(GetCancellationToken(cancellationToken));
        }



        public async Task<List<Payment>> FindAllPendingByTerminalAsync(
            string terminalId,
            IReadOnlyCollection<Guid> callerTerminalIds = null,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(terminalId))
                return new List<Payment>();

            var dbSet = await GetDbSetAsync();

            var query = dbSet
                .Where(p => p.TerminalRef == terminalId
                         && p.PaymentStatus != PaymentStatus.Failed
                         && p.PaymentStatus != PaymentStatus.Canceled
                         && p.PaymentStatus != PaymentStatus.Completed
                         && p.PaymentStatus != PaymentStatus.PushedWaitingFatourati);

            // Narrow a shared terminal code to the caller's BOX - see the note on
            // FindForCancellationAsync. A code identifies a merchant now, not a phone.
            if (callerTerminalIds != null)
                query = ApplyTerminalScope(query, callerTerminalIds);

            return await query
                .OrderBy(p => p.CreationTime)
                .ToListAsync(GetCancellationToken(cancellationToken));
        }

        /// <summary>
        /// MULTI-MERCHANT (E8/S8.1). The terminal predicate, generalised from one id to a SET so a box can
        /// read the history of the merchants standing on it. For a set of one it emits the identical
        /// <c>TerminalId = @p</c> the single-terminal read always emitted, which is every caller today.
        ///
        /// <para>
        /// <c>Guid.Empty</c> keeps its pre-existing meaning: NO terminal predicate at all. That escape
        /// hatch is not introduced here — the previous code read <c>if (terminalId != Guid.Empty)</c>, and
        /// the Epic 0 characterization records that an all-zeros terminal claim returns the whole table.
        /// It is preserved verbatim rather than silently closed inside a refactor; closing it is its own
        /// change, with its own test.
        /// </para>
        /// </summary>
        private static IQueryable<Payment> ApplyTerminalScope(
            IQueryable<Payment> query,
            IReadOnlyCollection<Guid> terminalIds)
        {
            var scoped = terminalIds == null
                ? new List<Guid>()
                : terminalIds.Where(id => id != Guid.Empty).Distinct().ToList();

            if (scoped.Count == 0)
            {
                return query;
            }

            if (scoped.Count == 1)
            {
                var only = scoped[0];
                return query.Where(p => p.TerminalId == only);
            }

            return query.Where(p => p.TerminalId.HasValue && scoped.Contains(p.TerminalId.Value));
        }

        public async Task<List<Payment>> GetPaymentHistoryAsync(
            IReadOnlyCollection<Guid> terminalIds,
            int skipCount,
            int maxResultCount,
            string sorting = "CreationTime desc",
            DateTime? startDate = null,
            DateTime? endDate = null,
            PaymentStatus? status = null,
            string paymentMethod = null,
            string fatouratiTransactionNumber = null,
            decimal? minAmount = null,
            decimal? maxAmount = null,
            CancellationToken cancellationToken = default)
        {
            var dbSet = await GetDbSetAsync();
            var query = ApplyTerminalScope(dbSet.AsQueryable(), terminalIds);

            if (startDate.HasValue)
                query = query.Where(p => p.CreationTime >= startDate.Value);

            if (endDate.HasValue)
                query = query.Where(p => p.CreationTime <= endDate.Value);

            if (status.HasValue)
                query = query.Where(p => p.PaymentStatus == status.Value);

            if (!string.IsNullOrWhiteSpace(paymentMethod))
                query = query.Where(p => p.PaymentMethod == paymentMethod);

            // ?? New filters
            if (!string.IsNullOrWhiteSpace(fatouratiTransactionNumber))
                query = query.Where(p => p.ExternalRef.Contains(fatouratiTransactionNumber));

            if (minAmount.HasValue)
                query = query.Where(p => p.TotalAmount >= minAmount.Value);

            if (maxAmount.HasValue)
                query = query.Where(p => p.TotalAmount <= maxAmount.Value);

            if (!string.IsNullOrWhiteSpace(sorting) && CMIBills.Payment.Security.SortingSanitizer.IsSafe(sorting)) // F-22
                query = query.OrderBy(sorting);
            else
                query = query.OrderByDescending(p => p.CreationTime);

            return await query
                .Skip(skipCount)
                .Take(maxResultCount)
                .ToListAsync(GetCancellationToken(cancellationToken));
        }


        public async Task<long> GetPaymentHistoryCountAsync(
            IReadOnlyCollection<Guid> terminalIds,
            DateTime? startDate = null,
            DateTime? endDate = null,
            PaymentStatus? status = null,
            string paymentMethod = null,
            string fatouratiTransactionNumber = null,
            decimal? minAmount = null,
            decimal? maxAmount = null,
            CancellationToken cancellationToken = default)
        {
            var dbSet = await GetDbSetAsync();
            var query = ApplyTerminalScope(dbSet.AsQueryable(), terminalIds);

            if (startDate.HasValue)
                query = query.Where(p => p.CreationTime >= startDate.Value);

            if (endDate.HasValue)
                query = query.Where(p => p.CreationTime <= endDate.Value);

            if (status.HasValue)
                query = query.Where(p => p.PaymentStatus == status.Value);

            if (!string.IsNullOrWhiteSpace(paymentMethod))
                query = query.Where(p => p.PaymentMethod == paymentMethod);

            // ?? New filters
            if (!string.IsNullOrWhiteSpace(fatouratiTransactionNumber))
                query = query.Where(p => p.ExternalRef.Contains(fatouratiTransactionNumber));

            if (minAmount.HasValue)
                query = query.Where(p => p.TotalAmount >= minAmount.Value);

            if (maxAmount.HasValue)
                query = query.Where(p => p.TotalAmount <= maxAmount.Value);

            return await query.CountAsync(GetCancellationToken(cancellationToken));
        }




        /// <summary>
        /// The aggregator's status callback. It has no terminal session, so the DEVICE is identified
        /// by the serial number the aggregator echoes back rather than by a session claim.
        ///
        /// <para>
        /// <paramref name="serialNumber"/> is a narrowing, not a validation, and that distinction is
        /// the fix. The caller already compared the found payment's serial to the echoed one and threw
        /// on a mismatch - which is correct when there is one payment and actively wrong when a
        /// terminal code covers N phones: the query returns the most recent match, that match belongs
        /// to a sibling device, and a callback for a perfectly good payment is rejected because a
        /// different payment was fetched. Narrowing here finds the right row instead. The caller's
        /// comparison is left in place and simply becomes a tautology on this path.
        /// </para>
        ///
        /// <para>
        /// Applied only when a serial is supplied, because <c>Payment.SerialNumber</c> is populated on
        /// about 87% of live rows - the remainder predate it - and an unconditional predicate would
        /// make those callbacks stop resolving.
        /// </para>
        /// </summary>
        public async Task<Payment> FindByTerminalPdvTokenRefAndStatusAsync(
            string terminalId,
            string pdvCode,
            string tokenRef,
            PaymentStatus status,
            string serialNumber = null,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(terminalId) ||
                string.IsNullOrWhiteSpace(pdvCode) ||
                string.IsNullOrWhiteSpace(tokenRef))
                return null;

            var dbSet = await GetDbSetAsync();

            var query = dbSet
                .Where(p => p.TerminalRef == terminalId
                         && p.PdvCode == pdvCode
                         && p.TransactionRef == tokenRef
                         && p.PaymentStatus == status);

            if (!string.IsNullOrWhiteSpace(serialNumber))
                query = query.Where(p => p.SerialNumber == serialNumber);

            return await query
                .OrderByDescending(p => p.CreationTime)
                .FirstOrDefaultAsync(GetCancellationToken(cancellationToken));
        }

        public async Task<Payment> FindByFatouratiTransactionRefAsync(
            string fatouratiTransactionRef,
            CancellationToken cancellationToken = default)
        {
            return await (await GetDbSetAsync())
                .FirstOrDefaultAsync(p => p.ExternalRef == fatouratiTransactionRef,
                    cancellationToken);
        }

        /// <summary>
        /// <c>callerTerminalIds</c> narrows a shared terminal code down to the caller's BOX, and on
        /// this method it is the difference between a phone cancelling its own payment and a phone
        /// cancelling its neighbour's.
        ///
        /// <para>
        /// <c>TerminalRef</c> is the CMI terminal <i>code</i>, and a code now belongs to a merchant
        /// rather than to a device - one SoftPOS merchant runs N phones under one code. So this
        /// predicate, which used to select one terminal's payments, selects the whole shop's.
        /// </para>
        ///
        /// <para>
        /// <b>A BOX, not a single id, and that distinction is load-bearing.</b> A payment row is banked
        /// against the MERCHANT's terminal, while the session belongs to the BOX that took it - the two
        /// differ on a multi-merchant terminal, which is why <c>LogMerchantAttribution</c> takes
        /// <c>merchantTerminalId</c> and <c>sessionTerminalId</c> as separate arguments. Narrowing to
        /// the session id alone would leave a host unable to cancel or read back a payment it took for
        /// one of its merchants. Pass
        /// <c>IAccessibleActorScopeResolver.ResolveBoxTerminalIdsAsync(sessionTerminalId)</c>, which is
        /// <c>{ terminalId }</c> for a Standalone or Hosted row - every SoftPOS phone - and
        /// <c>{ host + its hosted merchants }</c> for a Host.
        /// </para>
        ///
        /// <para>
        /// It narrows by <c>TerminalId</c> - the terminal row's GUID - and deliberately not by the
        /// serial number, even though the device presents one. <c>TerminalId</c> is populated on 100%
        /// of live payment rows while the serial is on 87%, so a serial predicate would silently hide
        /// the older eighth of every merchant's history.
        /// </para>
        ///
        /// <para>
        /// Optional, and null-safe, for the same reason the <c>pdvCode</c> and <c>creancierId</c>
        /// narrowings above it are: a back-office or batch caller has no session and legitimately means
        /// the whole code. Device-facing callers must pass it.
        /// </para>
        /// </summary>
        public async Task<Payment> FindForCancellationAsync(
            string tokenRef,
            string terminalId,
            string pdvCode,
            string creancierId,
            IReadOnlyCollection<Guid> callerTerminalIds = null,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(tokenRef) || string.IsNullOrWhiteSpace(terminalId))
                return null;

            var dbSet = await GetDbSetAsync();

            var query = dbSet.Where(p =>
                p.TransactionRef == tokenRef
                && p.TerminalRef == terminalId
                && (p.PaymentStatus == PaymentStatus.Completed
                    || p.PaymentStatus == PaymentStatus.Autorized
                    || p.PaymentStatus == PaymentStatus.Initiated
                    || p.PaymentStatus == PaymentStatus.MethodSelected
                    || p.PaymentStatus == PaymentStatus.PushedWaitingApp2App
                    || p.PaymentStatus == PaymentStatus.Pending));

            if (!string.IsNullOrWhiteSpace(pdvCode))
                query = query.Where(p => p.PdvCode == pdvCode);

            if (!string.IsNullOrWhiteSpace(creancierId))
                query = query.Where(p => p.CreancierId == creancierId);

            if (callerTerminalIds != null)
                query = ApplyTerminalScope(query, callerTerminalIds);

            return await query
                .OrderByDescending(p => p.CreationTime)
                .FirstOrDefaultAsync(GetCancellationToken(cancellationToken));
        }

    }
}