namespace CMIBills.MerchantConfiguration.Billers
{
    public class BillerUpdateDto : BillerUpdateDtoBase
    {
        /// <summary>
        /// EXTRACTIVE (a creditor) or DECLARATIVE (a merchant whose "bills" are its articles).
        /// Leave null to mean "not yet classified" - an unclassified biller is still returned
        /// everywhere, so omitting this is safe. See <c>BillerTypes</c>.
        /// </summary>
        public string? BillerType { get; set; }

        /// <summary>Path to the biller's logo. A path, not the image.</summary>
        public string? LogoPath { get; set; }

        //Write your custom code here...

        // Biller lifecycle flags. These decide whether a biller's payments can be canceled,
        // confirmed, refunded, reversed, deleted, or auto-confirmed - they are read by the API, by
        // gRPC, and by the Payment service (Fatourati flow), yet had no write path and were settable
        // only by raw SQL. Wired through the .Extended app-service override (not the positional
        // manager call), the same way BillerType/LogoPath are.
        public bool IsCancelable { get; set; } = false;
        public bool IsConfirmable { get; set; } = false;
        public bool IsRefundable { get; set; } = false;
        public bool IsReversible { get; set; } = false;
        public bool IsDeletable { get; set; } = false;
        public bool IsAutoConfirmed { get; set; } = false;
    }
}