using Volo.Abp;

namespace CMIBills.Shared.Payments
{
    /// <summary>
    /// A payment-method code that cannot be translated for the boundary it reached: unknown, blank, or —
    /// on the Fatourati SOAP boundary — the QR method that never goes to Fatourati.
    ///
    /// <para>
    /// Code <see cref="ErrorCode"/>. Both services map it to HTTP 400: the caller sent a value the contract
    /// does not allow and can fix the request. This replaces the former <c>""</c> fallback, which travelled
    /// to Fatourati as an empty <c>modeID</c> and came back as a MAC refusal with no pointer to the cause.
    /// The offending value is carried in <c>Data["PaymentMethod"]</c>, never in the message the client sees.
    /// </para>
    /// </summary>
    public class UnsupportedPaymentMethodException : BusinessException
    {
        public const string ErrorCode = "PAYMENT_UNSUPPORTED_PAYMENT_METHOD";

        public UnsupportedPaymentMethodException(string? paymentMethod)
            : base(ErrorCode, "The payment method is not supported on this path.")
        {
            PaymentMethod = paymentMethod;
            WithData("PaymentMethod", paymentMethod ?? string.Empty);
        }

        /// <summary>The value that was refused, as received (null when the caller sent none).</summary>
        public string? PaymentMethod { get; }
    }
}
