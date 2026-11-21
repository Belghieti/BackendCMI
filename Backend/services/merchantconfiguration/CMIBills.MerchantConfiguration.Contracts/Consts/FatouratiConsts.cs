using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.MerchantConfiguration.Consts
{
    public static class FatouratiConsts
    {
        private const string DefaultSorting = "{0}CreationTime desc";

        public const string DefaultPaymentChannel = "9";
        public const string DefaultRefTxSysPmt = "";
        public const string DefaultCategorieCreance = "0";
        //public const string DefaultEmpreintPaiement = "0000";
        //public const string DefaultCodeAutorisation = "247905";
        public const string FatouratiSuccessCode = "000";

        /// <summary>
        /// Validation pattern for the TPE-supplied <c>PaymentMode</c> on the catalogue requests: the platform's
        /// INTERNAL payment-method codes <c>1</c> card · <c>2</c> QR · <c>3</c> cash · <c>4</c> cheque, exact match
        /// (ADR-002). Repeats <c>CMIBills.Shared.Payments.PaymentMethodVocabulary.Internal.Pattern</c> because this
        /// Contracts project does not reference the shared package; a MenuTests test pins the two together.
        /// </summary>
        public const string PaymentMethodCodePattern = "^[1-4]$";
    }
}
