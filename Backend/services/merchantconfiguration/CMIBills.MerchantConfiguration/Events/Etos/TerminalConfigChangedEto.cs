using System;
using Volo.Abp.EventBus;

namespace CMIBills.MerchantConfiguration.Events.Etos
{
    /// <summary>
    /// Cross-service signal that a terminal's own configuration changed in POSAuthentication
    /// (e.g. SoftPOS device code or a terminal-config update), so that terminal's cached configuration
    /// should be evicted. SUBSCRIBER-side copy; see <see cref="ActorConfigChangedEto"/> for why the type
    /// is duplicated per service rather than shared.
    /// </summary>
    [EventName("CMIBills.MerchantConfig.TerminalConfigChanged")]
    public class TerminalConfigChangedEto
    {
        public Guid TerminalId { get; set; }
    }
}
