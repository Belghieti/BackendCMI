using System.Collections.Generic;

namespace CMIBills.Shared.Payments
{
    /// <summary>
    /// The vocabularies a payment method is spoken in across the platform, and the one rule that keeps
    /// them apart.
    ///
    /// <para>
    /// <b>The rule (ADR-002).</b> The <see cref="Internal"/> code is the canonical value everywhere inside
    /// the platform: <c>Payment.PaymentMethod</c>, <c>ActorPaymentMethods.Code</c>, every TPE request and
    /// response, and <c>FatouratiSystemKeys.ModeID</c> — the triplet that selects a MAC signing secret is
    /// keyed by the internal code. Translation happens only at the two external boundaries, through
    /// <see cref="PaymentMethodCodeMapper"/>: the Fatourati SOAP envelope speaks <see cref="FatouratiWire"/>;
    /// the CMI aggregator speaks <see cref="AggregatorMode"/> on outgoing token requests and
    /// <see cref="AggregatorMethod"/> on incoming initiate / last-token payloads. Nothing else translates,
    /// and nothing stores a translated value.
    /// </para>
    ///
    /// <para>
    /// <b>Why it is spelled out.</b> Before this class existed the same request path produced the SOAP
    /// <c>modeID</c> under three conventions — mapped, then overridden with the raw internal code, and
    /// forwarded raw by the catalogue service — so one cash payment consulted Fatourati as <c>3</c> and
    /// confirmed itself as <c>2</c>, each selecting a different key row. Card is <c>1</c> in both
    /// vocabularies, which is why the drift stayed invisible on card-only test campaigns.
    /// </para>
    /// </summary>
    public static class PaymentMethodVocabulary
    {
        /// <summary>Internal codes — the platform's own, canonical vocabulary.</summary>
        public static class Internal
        {
            public const string Card = "1";

            /// <summary>
            /// Fatourati QR: the customer pays in the Fatourati app. The platform never calls the Fatourati
            /// SOAP API for it, so this code has no <see cref="FatouratiWire"/> equivalent.
            /// </summary>
            public const string Fatourati = "2";

            public const string Cash = "3";
            public const string Cheque = "4";

            /// <summary>
            /// The validation pattern for a TPE-supplied internal code, for <c>[RegularExpression]</c> on the
            /// request DTOs of both services. Exact match — internal codes are never trimmed or case-folded.
            /// </summary>
            public const string Pattern = "^[1-4]$";

            public static readonly IReadOnlyList<string> All = new[] { Card, Fatourati, Cash, Cheque };
        }

        /// <summary>
        /// Fatourati SOAP <c>&lt;modeID&gt;</c> values. Written on the envelope and hashed into the MAC —
        /// nowhere else. Card is the same digit as <see cref="Internal.Card"/>; cash is not.
        /// </summary>
        public static class FatouratiWire
        {
            public const string Card = "1";
            public const string Cash = "2";
            public const string Cheque = "4";
        }

        /// <summary>CMI aggregator <c>paymentMode</c> on an outgoing token request.</summary>
        public static class AggregatorMode
        {
            public const string Tpe = "TPE";
            public const string MultiCanal = "MULTI_CANAL";
            public const string External = "EXTERNAL";
            public const string Cash = "CASH";
        }

        /// <summary>CMI aggregator <c>paymentMethod</c> names on incoming initiate / last-token payloads.</summary>
        public static class AggregatorMethod
        {
            public const string PaymentCard = "PAYMENT_CARD";
            public const string QrCodeFatourati = "QR_CODE_FATOURATI";
        }
    }
}
