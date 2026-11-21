using System.Text.Json;
using System.Text.Json.Serialization;
using CMIBills.MerchantConfiguration.Services.Dtos.TerminalConfigurations;

namespace CMIBills.MerchantConfiguration.Entities.Views
{
    /// <summary>
    /// D13. The INBOUND shape of one element of <c>vw_terminal_configuration2.payment_methods_data</c>.
    ///
    /// <para>
    /// The view emits a FLAT object per method — <c>min_amount</c>, <c>max_amount</c>,
    /// <c>transaction_fee</c>, <c>limits_override</c> — while the OUTBOUND
    /// <see cref="PaymentMethodDto"/> the TPE parses nests those under <c>limits</c> and
    /// <c>commission</c>. Deserialising the view's JSON straight into the outbound DTO therefore bound
    /// neither key: every terminal in the fleet received the mapper's <c>?? 0.5m</c> / <c>?? 50000m</c>
    /// / <c>?? 0m</c> fallbacks instead of its configured limits and fee, and the real values were
    /// discarded on the floor.
    /// </para>
    ///
    /// <para>
    /// This type separates the two contracts. It DERIVES from <see cref="PaymentMethodDto"/> so the
    /// keys the view and the DTO already agree on (method_id, priority, configuration,
    /// supported_payment_flows, …) keep binding exactly as before, and adds the flat keys the view
    /// actually emits. It is a read model only: it is never serialised, so the outbound payload the
    /// deployed fleet parses is byte-identical in SHAPE — only the numbers inside it become correct.
    /// </para>
    /// </summary>
    public class TerminalPaymentMethodRow : PaymentMethodDto
    {
        /// <summary>View: <c>PaymentMethods."MinAmount"</c> — the method's catalogue floor.</summary>
        [JsonPropertyName("min_amount")]
        public decimal? CatalogueMinAmount { get; set; }

        /// <summary>View: <c>PaymentMethods."MaxAmount"</c> — the method's catalogue ceiling.</summary>
        [JsonPropertyName("max_amount")]
        public decimal? CatalogueMaxAmount { get; set; }

        /// <summary>
        /// View: <c>COALESCE(ActorPaymentMethods."FeesOverride", PaymentMethods."TransactionFee")</c>.
        /// Already RESOLVED in SQL — the per-actor override has won or lost before it reaches here, so
        /// this is the effective fee and nothing further may reinterpret it.
        /// </summary>
        [JsonPropertyName("transaction_fee")]
        public decimal? EffectiveTransactionFee { get; set; }

        /// <summary>
        /// View: <c>ActorPaymentMethods."LimitsOverride"</c>, verbatim and UNRESOLVED — the one input
        /// the view hands over without deciding. The column is free-form text, so this arrives as a
        /// JSON string containing JSON (or, if a deployment ever types the column as jsonb, as an
        /// embedded object). Parsed defensively by
        /// <c>TerminalConfigurationAppService.ParseLimitsOverride</c>; a value that does not parse is
        /// logged and ignored, never thrown.
        /// </summary>
        [JsonPropertyName("limits_override")]
        public JsonElement? LimitsOverride { get; set; }
    }
}
