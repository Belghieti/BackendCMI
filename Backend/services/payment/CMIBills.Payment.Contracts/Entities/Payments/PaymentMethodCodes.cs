using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.Payment.Entities.Payments
{
    /// <summary>
    /// The platform's INTERNAL payment-method codes — canonical everywhere inside CMIBills (ADR-002): the
    /// <c>Payment.PaymentMethod</c> column, <c>ActorPaymentMethods.Code</c>, every TPE request and response,
    /// and <c>FatouratiSystemKeys.ModeID</c>. Fatourati's own <c>modeID</c> digits and the aggregator's names
    /// are different vocabularies, translated only at those two boundaries by
    /// <c>CMIBills.Shared.Payments.PaymentMethodCodeMapper</c>. This class repeats the shared
    /// <c>PaymentMethodVocabulary.Internal</c> values because Payment.Contracts does not reference the
    /// shared package; a test pins the two together.
    /// </summary>
    public static class PaymentMethodCodes
    {
        public const string CARD = "1";
        /// <summary>Fatourati QR — paid in the Fatourati app; the platform never calls the Fatourati SOAP API for it.</summary>
        public const string FATOURATI = "2";
        public const string CASH = "3";
        public const string CHEQUE = "4";

        /// <summary>Validation pattern for a TPE-supplied code (<c>[RegularExpression]</c> on the request DTOs). Exact match.</summary>
        public const string Pattern = "^[1-4]$";
    }
}
