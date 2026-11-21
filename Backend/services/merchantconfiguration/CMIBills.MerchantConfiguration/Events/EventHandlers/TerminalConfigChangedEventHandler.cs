using System;
using System.Threading.Tasks;
using CMIBills.MerchantConfiguration.Events.Etos;
using CMIBills.MerchantConfiguration.TpeConfiguration;
using Microsoft.Extensions.Logging;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus.Distributed;

namespace CMIBills.MerchantConfiguration.Events.EventHandlers
{
    /// <summary>
    /// PART 2 — cross-service cache invalidation. When POSAuthentication reports a terminal-owned config
    /// change (SoftPOS device code / terminal-config update), evict that terminal's cached configuration.
    ///
    /// Idempotent and NEVER throws (see <see cref="ActorConfigChangedEventHandler"/>).
    /// </summary>
    public class TerminalConfigChangedEventHandler :
        IDistributedEventHandler<TerminalConfigChangedEto>,
        ITransientDependency
    {
        private readonly TerminalConfigCacheInvalidator _invalidator;
        private readonly ILogger<TerminalConfigChangedEventHandler> _logger;

        public TerminalConfigChangedEventHandler(
            TerminalConfigCacheInvalidator invalidator,
            ILogger<TerminalConfigChangedEventHandler> logger)
        {
            _invalidator = invalidator;
            _logger = logger;
        }

        public async Task HandleEventAsync(TerminalConfigChangedEto eventData)
        {
            try
            {
                if (eventData == null || eventData.TerminalId == Guid.Empty)
                {
                    return;
                }

                await _invalidator.InvalidateTerminalAsync(eventData.TerminalId);

                _logger.LogInformation(
                    "Handled TerminalConfigChanged for terminal {TerminalId} — cache invalidated.",
                    eventData.TerminalId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Failed to handle TerminalConfigChanged for terminal {TerminalId}; continuing.",
                    eventData?.TerminalId);
            }
        }
    }
}
