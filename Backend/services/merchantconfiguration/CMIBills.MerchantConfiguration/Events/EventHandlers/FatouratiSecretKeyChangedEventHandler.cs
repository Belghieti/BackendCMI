using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus.Distributed;
using CMIBills.Shared.Etos.MerchantConfigs;
using CMIBills.Shared.Fatourati;

namespace CMIBills.MerchantConfiguration.Events.EventHandlers
{
    /// <summary>
    /// Even in the publishing service we listen to the event so that any
    /// in-process cache (across replicas) stays consistent.
    /// </summary>
    public class FatouratiSecretKeyChangedEventHandler :
        IDistributedEventHandler<FatouratiSecretKeyChangedEvent>,
        ITransientDependency
    {
        private readonly IFatouratiSecretKeyResolver _resolver;
        private readonly ILogger<FatouratiSecretKeyChangedEventHandler> _logger;

        public FatouratiSecretKeyChangedEventHandler(
            IFatouratiSecretKeyResolver resolver,
            ILogger<FatouratiSecretKeyChangedEventHandler> logger)
        {
            _resolver = resolver;
            _logger = logger;
        }

        public async Task HandleEventAsync(FatouratiSecretKeyChangedEvent eventData)
        {
            await _resolver.InvalidateAsync(
                eventData.AquereurID, eventData.TypeCanal, eventData.ModeID);

            _logger.LogInformation(
                "Invalidated local Fatourati key cache for ({Aquereur}/{TypeCanal}/{ModeID}) — change={ChangeType}",
                eventData.AquereurID, eventData.TypeCanal, eventData.ModeID, eventData.ChangeType);
        }
    }
}
