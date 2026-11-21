using System;
using static CMIBills.Shared.Payments.PaymentMethodVocabulary;

namespace CMIBills.Shared.Payments
{
    /// <summary>
    /// The only place a payment-method code changes vocabulary. <see cref="PaymentMethodVocabulary"/> states
    /// the rule; this class applies it. Every method is pure. Unknown or unsupported input fails loud with
    /// <see cref="UnsupportedPaymentMethodException"/> — never an empty string.
    /// </summary>
    public static class PaymentMethodCodeMapper
    {
        /// <summary>True for exactly the four <see cref="Internal"/> codes. No trimming, no case folding.</summary>
        public static bool IsKnownInternal(string? code) =>
            code == Internal.Card || code == Internal.Fatourati || code == Internal.Cash || code == Internal.Cheque;

        /// <summary>Returns the code unchanged when it is a known internal code; throws otherwise.</summary>
        public static string EnsureKnownInternal(string? code) =>
            IsKnownInternal(code) ? code! : throw new UnsupportedPaymentMethodException(code);

        /// <summary>
        /// Internal → Fatourati SOAP <c>modeID</c>: card <c>1→1</c>, cash <c>3→2</c>, cheque <c>4→4</c>.
        /// <see cref="Internal.Fatourati"/> (QR) is refused: the platform never calls the Fatourati SOAP API
        /// for it (the push flow skips Fatourati for method 2), so a request that reaches this boundary
        /// carrying it is a contract error, not a value to translate.
        /// </summary>
        public static string ToFatouratiWire(string? internalCode) => internalCode switch
        {
            Internal.Card => FatouratiWire.Card,
            Internal.Cash => FatouratiWire.Cash,
            Internal.Cheque => FatouratiWire.Cheque,
            _ => throw new UnsupportedPaymentMethodException(internalCode),
        };

        /// <summary>
        /// Internal → aggregator <c>paymentMode</c> on a token request: card → <c>TPE</c>, cash → <c>CASH</c>,
        /// QR and cheque → <c>EXTERNAL</c>. The pairs are moved here unchanged from the Payment service;
        /// whether cheque belongs under <c>EXTERNAL</c> is a business question tracked separately.
        /// </summary>
        public static string ToAggregatorMode(string? internalCode) => internalCode switch
        {
            Internal.Card => AggregatorMode.Tpe,
            Internal.Cash => AggregatorMode.Cash,
            Internal.Fatourati => AggregatorMode.External,
            Internal.Cheque => AggregatorMode.External,
            _ => throw new UnsupportedPaymentMethodException(internalCode),
        };

        /// <summary>
        /// Aggregator <c>paymentMethod</c> name → internal code, for incoming initiate / last-token payloads:
        /// <c>PAYMENT_CARD → 1</c>, <c>QR_CODE_FATOURATI → 2</c> (case-insensitive, trimmed). Null or blank →
        /// null. Any other value is returned trimmed and otherwise unchanged: the aggregator also sends
        /// internal codes, and what an unknown one means is the caller's decision (today the
        /// enabled-methods check refuses it). This is the one lenient method here, on purpose — it reads
        /// a partner payload; the others build ours.
        /// </summary>
        public static string? FromAggregatorMethod(string? aggregatorMethod)
        {
            if (string.IsNullOrWhiteSpace(aggregatorMethod))
            {
                return null;
            }

            var value = aggregatorMethod.Trim();

            if (value.Equals(AggregatorMethod.PaymentCard, StringComparison.OrdinalIgnoreCase))
            {
                return Internal.Card;
            }

            if (value.Equals(AggregatorMethod.QrCodeFatourati, StringComparison.OrdinalIgnoreCase))
            {
                return Internal.Fatourati;
            }

            return value;
        }
    }
}
