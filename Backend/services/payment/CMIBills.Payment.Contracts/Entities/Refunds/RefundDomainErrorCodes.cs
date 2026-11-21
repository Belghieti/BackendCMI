using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.Payment.Entities.Refunds
{
    public static class RefundDomainErrorCodes
    {
        public const string TransactionNotFound = "tx.not.found";

        // Disabled by the refund notify rework: "tokenRef" was removed from the frozen wire
        // contract, so the token guard it backed can no longer be evaluated and this code can
        // never be emitted. Kept commented (not deleted) to preserve the error-code catalog history.
        // public const string TokenNotFound = "token.not.found";

        public const string TransactionAlreadyRefunded = "tx.already.refunded";
        public const string AmountIncorrect = "amount.incorrect";

        /// <summary>
        /// The notified "statutTx" is not part of the agreed refund vocabulary
        /// (SUCCESS / COMPLETED / PENDING / FAILED / REJECTED). The notification is rejected:
        /// a status is never guessed on a financial record.
        /// </summary>
        public const string StatutTxInvalid = "statut.tx.invalid";
    }
}
