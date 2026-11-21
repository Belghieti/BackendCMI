namespace CMIBills.Payment.Refunds
{
    public partial interface IRefundRepository
    {
        Task<Refund> FindByPaymentRefAsync(
            string paymentRef,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Finds the refund already recorded for a Fatourati transaction. There is no partial
        /// refund, so a payment carries at most one refund: this is what makes the refund notify
        /// endpoint idempotent (a replay is matched here instead of inserting a duplicate row).
        /// </summary>
        Task<Refund> FindByFatouratiTransactionRefAsync(
            string fatouratiTransactionRef,
            CancellationToken cancellationToken = default);
    }
}