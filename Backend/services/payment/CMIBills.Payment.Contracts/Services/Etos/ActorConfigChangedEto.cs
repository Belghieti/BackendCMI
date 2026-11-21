using System;
using Volo.Abp.EventBus;

namespace CMIBills.Payment.Services.Etos
{
    /// <summary>
    /// PUBLISHER-side copy (Payment). Emitted when an actor's payment configuration changes
    /// (ActorPaymentMode / ActorPaymentMethod) so MerchantConfiguration can evict the cached terminal
    /// configuration/menu for every terminal whose chain includes this actor.
    ///
    /// The distributed event bus routes by the shared <c>[EventName]</c>, not by CLR type identity, so
    /// the subscriber (MerchantConfiguration) declares its own identically-named, JSON-compatible type.
    /// The shared package (B3G.CMIBills.Shared) is consumed as NuGet and cannot be republished in this
    /// offline environment, so the ETO is intentionally duplicated per service rather than shared.
    /// </summary>
    [EventName("CMIBills.MerchantConfig.ActorConfigChanged")]
    public class ActorConfigChangedEto
    {
        public Guid ActorId { get; set; }

        /// <summary>Informational: "PaymentMode" | "PaymentMethod" (diagnostics only).</summary>
        public string? Kind { get; set; }
    }
}
