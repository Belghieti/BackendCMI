namespace CMIBills.MerchantConfiguration.Bills
{
    public class BillDto : BillDtoBase
    {

        /// <summary>
        /// Path to this bill's own logo/illustration. On the DECLARATIVE side a "bill" is an ARTICLE
        /// in a shop and has its own picture; on the extractive side this is usually null and the
        /// biller's logo is what a terminal shows.
        /// </summary>
        public string? LogoPath { get; set; }

        //Write your custom code here...
    }
}