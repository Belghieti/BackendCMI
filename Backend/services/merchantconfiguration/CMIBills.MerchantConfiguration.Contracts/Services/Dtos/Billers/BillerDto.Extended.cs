namespace CMIBills.MerchantConfiguration.Billers
{
    public class BillerDto : BillerDtoBase
    {

        /// <summary>
        /// EXTRACTIVE (a creditor) or DECLARATIVE (a merchant whose "bills" are its articles).
        /// NULL means not yet classified — see <c>BillerTypes</c>.
        /// </summary>
        public string? BillerType { get; set; }

        /// <summary>Path to the biller's logo. A path, not the image.</summary>
        public string? LogoPath { get; set; }

        //Write your custom code here...

        public bool IsCancelable { get; set; }
        public bool IsConfirmable { get; set; }
        public bool IsRefundable { get; set; }
        public bool IsReversible { get; set; }
        public bool IsDeletable { get; set; }
        public bool IsAutoConfirmed { get; set; }

    }
}