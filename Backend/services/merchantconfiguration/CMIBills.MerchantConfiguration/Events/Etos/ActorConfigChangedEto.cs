using System;
using Volo.Abp.EventBus;

namespace CMIBills.MerchantConfiguration.Events.Etos
{
    /// <summary>
    /// Cross-service signal that an actor's payment configuration changed in another service
    /// (Payment: ActorPaymentMode / ActorPaymentMethod), so any terminal whose Terminal → PDV → Operator
    /// chain includes this actor may have a stale cached configuration/menu.
    ///
    /// This is the SUBSCRIBER-side copy. The distributed event bus routes by the shared <c>[EventName]</c>,
    /// not by CLR type identity, so the publisher (Payment) declares its own identically-named,
    /// JSON-compatible type — the shared package (B3G.CMIBills.Shared) is consumed as NuGet and cannot be
    /// republished offline, so we do not add a single shared type here.
    /// </summary>
    [EventName("CMIBills.MerchantConfig.ActorConfigChanged")]
    public class ActorConfigChangedEto
    {
        public Guid ActorId { get; set; }

        /// <summary>Informational: "PaymentMode" | "PaymentMethod" | "MenuLine" (diagnostics only).</summary>
        public string? Kind { get; set; }
    }
}
