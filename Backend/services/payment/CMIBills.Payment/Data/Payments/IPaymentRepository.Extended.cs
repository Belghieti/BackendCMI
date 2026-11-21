using CMIBills.Payment.Enums.Payments;

namespace CMIBills.Payment.Payments
{
    public partial interface IPaymentRepository
    {
        Task<Payment> FindByReferenceAsync(string PaymentReference, CancellationToken cancellationToken = default);
        Task<Payment> FindByExternalRefAsync(string externalRef, CancellationToken cancellationToken = default);
        /// <summary>
        /// <paramref name="callerTerminalIds"/> narrows a shared terminal code down to the caller's
        /// BOX - the set from <c>ResolveBoxTerminalIdsAsync</c>, which is one id for a phone and the
        /// host plus its merchants for a multi-merchant terminal.
        ///
        /// <para>
        /// <c>terminalId</c> here is the CMI terminal <i>code</i> (<c>Payment.TerminalRef</c>), and a
        /// code identifies a MERCHANT now, not a device: one SoftPOS merchant runs N phones under one
        /// code. Left null these predicates therefore select the whole shop's payments, which is what a
        /// back-office or batch caller means and is emphatically not what a phone means. Every
        /// device-facing caller passes the authenticated session's terminal id.
        /// </para>
        ///
        /// <para>
        /// The narrowing is on <c>TerminalId</c>, the terminal row's GUID, and not on the serial
        /// number: the GUID is populated on 100% of live payment rows and the serial on 87%, so a
        /// serial predicate would silently hide the older eighth of a merchant's history.
        /// </para>
        /// </summary>
        Task<Payment> FindByTokenRefAndTerminalAsync(string tokenRef, string terminalId, IReadOnlyCollection<Guid> callerTerminalIds = null, CancellationToken cancellationToken = default);
        /// <inheritdoc cref="FindByTokenRefAndTerminalAsync"/>
        Task<Payment> FindByBdvAndTerminalAsync(string pdvCode, string terminalId, IReadOnlyCollection<Guid> callerTerminalIds = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// MULTI-MERCHANT (E8/S8.1). <paramref name="terminalIds"/> is the caller's whole BOX — one id for
        /// every terminal in the fleet today, several when a host reads back what its merchants took.
        /// Ids equal to <c>Guid.Empty</c> are dropped; a set left with none applies no terminal predicate,
        /// which is the pre-existing all-zeros escape hatch, preserved deliberately.
        /// </summary>
        Task<long> GetPaymentHistoryCountAsync(
             IReadOnlyCollection<Guid> terminalIds,
             DateTime? startDate = null,
             DateTime? endDate = null,
             PaymentStatus? status = null,
             string paymentMethod = null,
             string fatouratiTransactionNumber = null,
             decimal? minAmount = null,
             decimal? maxAmount = null,
             CancellationToken cancellationToken = default);

        /// <inheritdoc cref="GetPaymentHistoryCountAsync"/>
        Task<List<Payment>> GetPaymentHistoryAsync(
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
            CancellationToken cancellationToken = default);

        Task<Payment> FindNextPendingByTerminalAsync(
            Guid terminalId,
            CancellationToken cancellationToken = default);
        /// <inheritdoc cref="FindByTokenRefAndTerminalAsync"/>
        Task<List<Payment>> FindAllPendingByTerminalAsync(
            string terminalId,
            IReadOnlyCollection<Guid> callerTerminalIds = null,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// The aggregator status callback. <paramref name="serialNumber"/> identifies the DEVICE when a
        /// terminal code covers several, since this caller has no terminal session to read one from.
        /// Applied only when supplied - see the implementation for why.
        /// </summary>
        Task<Payment> FindByTerminalPdvTokenRefAndStatusAsync(
            string terminalId,
            string pdvCode,
            string tokenRef,
            PaymentStatus status,
            string serialNumber = null,
            CancellationToken cancellationToken = default);

        Task<Payment> FindByFatouratiTransactionRefAsync(
            string fatouratiTransactionRef,
            CancellationToken cancellationToken = default);

        /// <inheritdoc cref="FindByTokenRefAndTerminalAsync"/>
        Task<Payment> FindForCancellationAsync(
            string tokenRef,
            string terminalId,
            string pdvCode,
            string creancierId,
            IReadOnlyCollection<Guid> callerTerminalIds = null,
            CancellationToken cancellationToken = default);
    }
}