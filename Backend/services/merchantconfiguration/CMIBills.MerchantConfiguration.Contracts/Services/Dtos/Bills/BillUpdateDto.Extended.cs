namespace CMIBills.MerchantConfiguration.Bills
{
    public class BillUpdateDto : BillUpdateDtoBase
    {
        /// <summary>
        /// Path to this bill's own logo/illustration. On the DECLARATIVE side a "bill" is an ARTICLE
        /// in a shop and carries its own picture; on the extractive side it is usually left null and
        /// the biller's logo is what a terminal shows.
        /// </summary>
        public string? LogoPath { get; set; }

        //Write your custom code here...
    }
}