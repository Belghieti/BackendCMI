namespace CMIBills.Payment.Payments
{
    public static class PaymentConsts
    {
        private const string DefaultSorting = "{0}CreationTime desc";

        public const string DefaultPaymentChannel = "9";
        public const string DefaultEmpreintPaiement = "0000";
        public const string DefaultCodeAutorisation = "000000";
        public const string DefaultNumAutorisationPwcd = "000000";
        public const string DefaultCurrency = "504";
        public const string DefaultCodeReconciliation = "";

        // Config keys for the authorization defaults applied when the TPE input
        // omits CodeAutorisation / NumAutorisationPwcd (empty or null).
        public const string ConfigKeyDefaultCodeAutorisation = "RemoteServices:FatouratiService:DefaultCodeAutorisation";
        public const string ConfigKeyDefaultNumAutorisationPwcd = "RemoteServices:FatouratiService:DefaultNumAutorisationPwcd";

        public const string FatouratiDateFormat = "yyyyMMddHHmmss";

        public static readonly string[] AcceptedFatouratiDateFormats =
        {
            "yyyyMMddHHmmss",
            "ddMMyyyyHHmmss"
        };

        // Payment-method codes: internal codes are PaymentMethodCodes; Fatourati wire digits and aggregator
        // names live in CMIBills.Shared.Payments.PaymentMethodVocabulary and are only ever produced by the
        // shared PaymentMethodCodeMapper (ADR-002). The per-service Fatourati*/External* constants that used
        // to sit here were removed with the per-service mapper — one of them mapped QR to Fatourati "1".

        public const string PaymentTypeTotalFatourati = "Total";

        //  Fatourati Response Codes
        public const string FatouratiSuccessCode = "000"; // CONFIRME - ACCEPTE
        public const string FatouratiAlreadyConfirmedCode = "301"; // CONFIRME - TRANSACTION DEJA CONFIRMEE
        public const string FatouratiSystemErrorCode = "908"; // ERREUR SYSTEME FATOURATI
        public const string FatouratiSystemCreditorErrorCode = "909"; // ERREUR SYSTEME CREANCIER
        public const string FatouratiTimeoutCreditorCode = "910"; // TIME OUT CREANCIER

        public const string AggregatorDefaultCountryCode = "MA";
        public const string AggregatorDefaultCurrencyCode = "504";
        public const string AggregatorDefaultLanguageCode = "fr";

        public const string DefaultDeclarativeBillerCode = "9999";
        public const string DefaultDeclarativeBillCode = "06";

        public static string GetDefaultSorting(bool withEntityName)
        {
            return string.Format(DefaultSorting, withEntityName ? "Payment." : string.Empty);
        }

    }
}