using System;
using Volo.Abp.EventBus;

namespace CMIBills.POSAuthentication.Events.Etos
{
    /// <summary>
    /// PUBLISHER-side copy (POSAuthentication). Emitted when a terminal's own configuration changes
    /// (SoftPOS device code, terminal-config update) so MerchantConfiguration can evict that terminal's
    /// cached configuration.
    ///
    /// The distributed event bus routes by the shared <c>[EventName]</c>, not by CLR type identity, so
    /// the subscriber (MerchantConfiguration) declares its own identically-named, JSON-compatible type.
    /// The shared package (B3G.CMIBills.Shared) is consumed as NuGet and cannot be republished offline,
    /// so the ETO is intentionally duplicated per service rather than shared.
    /// </summary>
    [EventName("CMIBills.MerchantConfig.TerminalConfigChanged")]
    public class TerminalConfigChangedEto
    {
        public Guid TerminalId { get; set; }
    }
}
