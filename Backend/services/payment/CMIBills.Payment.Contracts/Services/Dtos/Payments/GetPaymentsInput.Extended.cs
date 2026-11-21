namespace CMIBills.Payment.Payments
{
    public class GetPaymentsInput : GetPaymentsInputBase
    {
        //Write your custom code here...

        /// <summary>
        /// Exact-match filter on <see cref="PaymentDto.PdvCode"/>. Exact and not Contains, unlike the
        /// neighbouring text filters: a PDV code is an identifier, and "1800000003" must not also
        /// match a longer code that happens to contain it.
        /// </summary>
        public string? PdvCode { get; set; }
    }
}