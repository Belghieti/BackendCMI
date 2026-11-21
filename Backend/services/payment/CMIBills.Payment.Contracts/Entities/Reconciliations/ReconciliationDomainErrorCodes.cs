using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.Payment.Entities.Reconciliations
{
    public static class ReconciliationDomainErrorCodes
    {
        /// <summary>No item supplied in the batch.</summary>
        public const string ItemsRequired = "reconciliation.items.required";

        /// <summary>More items than the agreed per-batch maximum.</summary>
        public const string ItemsLimitExceeded = "reconciliation.items.limit.exceeded";

        /// <summary>The requested batch does not exist.</summary>
        public const string BatchNotFound = "reconciliation.batch.not.found";
    }
}
