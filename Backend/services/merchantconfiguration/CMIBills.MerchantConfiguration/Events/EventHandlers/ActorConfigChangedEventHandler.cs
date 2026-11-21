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
    /// PART 2 — cross-service cache invalidation. When Payment reports an actor's payment-config change
    /// (ActorPaymentMode / ActorPaymentMethod), evict the caches for every terminal whose chain includes
    /// that actor, reusing the Part-1 choke point <see cref="TerminalConfigCacheInvalidator"/> (which does
    /// the actor → terminals fan-out and also clears the per-actor menu-visibility cache).
    ///
    /// Idempotent and NEVER throws: RabbitMQ delivery is at-least-once, an unknown/stale actor simply
    /// resolves to zero terminals, and a poison event must not wedge the queue.
    /// </summary>
    public class ActorConfigChangedEventHandler :
        IDistributedEventHandler<ActorConfigChangedEto>,
        ITransientDependency
    {
        private readonly TerminalConfigCacheInvalidator _invalidator;
        private readonly ILogger<ActorConfigChangedEventHandler> _logger;

        public ActorConfigChangedEventHandler(
            TerminalConfigCacheInvalidator invalidator,
            ILogger<ActorConfigChangedEventHandler> logger)
        {
            _invalidator = invalidator;
            _logger = logger;
        }

        public async Task HandleEventAsync(ActorConfigChangedEto eventData)
        {
            try
            {
                if (eventData == null || eventData.ActorId == Guid.Empty)
                {
                    return;
                }

                await _invalidator.InvalidateByActorAsync(eventData.ActorId);

                _logger.LogInformation(
                    "Handled ActorConfigChanged for actor {ActorId} (kind={Kind}) — caches invalidated.",
                    eventData.ActorId, eventData.Kind);
            }
            catch (Exception ex)
            {
                // Swallow: never wedge the queue. Short cache TTLs are the fallback if this eviction is lost.
                _logger.LogError(ex,
                    "Failed to handle ActorConfigChanged for actor {ActorId} (kind={Kind}); continuing.",
                    eventData?.ActorId, eventData?.Kind);
            }
        }
    }
}
