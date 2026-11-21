using CMIBills.Payment.Enums.Payments;

namespace CMIBills.Payment.Helpers
{
    public static class ReconciliationHelper
    {
        /// <summary>
        /// Maps the "statutTx" of a reconciliation element onto a payment status.
        /// Returns null when the value is not part of the agreed vocabulary: the caller must then
        /// reject the element. A status is never guessed on a financial record.
        /// </summary>
        /// <remarks>
        /// <para>
        /// Kept separate from <see cref="PaymentHelpers.MapFatouratiCheckStatusToPaymentStatus"/>,
        /// deliberately. They are two different contracts that merely overlap. This one is frozen
        /// with CMI (its "Statut de la transaction") and adds REMBOURSEE/REJETEE; the other tracks
        /// Fatourati's consultation API and has EN_ATTENTE_DE_PAIEMENT, which this one never
        /// receives. Folding them together would let a future change on either side silently
        /// rewrite the other, and the past ANNULEE bug is proof that these mappings do drift apart.
        /// A test pins the tokens they still share (REGLEE, AUTORISEE, ANNULEE) to the same result
        /// in both mappers, catching drift without welding the two contracts to each other.
        /// </para>
        /// </remarks>
        public static PaymentStatus? MapStatutTxToPaymentStatus(string? statutTx)
        {
            if (string.IsNullOrWhiteSpace(statutTx))
            {
                return null;
            }

            // Reconciliation vocabulary: REGLEE, AUTORISEE, ANNULEE, REMBOURSEE, REJETEE.
            // Every value is a single word, so a plain trim + upper-case is enough - unknown is
            // rejected, never guessed.
            return statutTx.Trim().ToUpperInvariant() switch
            {
                "REGLEE" => PaymentStatus.Completed,
                "AUTORISEE" => PaymentStatus.Autorized,
                "ANNULEE" => PaymentStatus.Canceled,
                "REMBOURSEE" => PaymentStatus.Refunded,
                "REJETEE" => PaymentStatus.Rejected,
                _ => null
            };
        }
    }
}
