namespace CMIBills.Payment.Payments
{
    public class PaymentDto : PaymentDtoBase
    {
        //Write your custom code here...

        /// <summary>
        /// The PDV this payment was taken at, as its CODE (e.g. "1800000003") — not a key. The column
        /// has been written on every payment since the table existed (4 109 of 4 110 rows on dev); it
        /// simply was never exposed, which is why the back office was told it had to reach the PDV by
        /// joining through the terminal. It does not.
        ///
        /// <para>
        /// Named for what it is. Calling a code an id is how the next person writes Guid.Parse on it.
        /// May be empty on older rows (405 on dev) — that is "unknown", not an error.
        /// </para>
        /// </summary>
        public string? PdvCode { get; set; }
    }
}