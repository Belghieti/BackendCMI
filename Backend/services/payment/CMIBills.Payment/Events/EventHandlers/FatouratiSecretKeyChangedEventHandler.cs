using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus.Distributed;
using CMIBills.Shared.Etos.MerchantConfigs;
using CMIBills.Shared.Fatourati;

namespace CMIBills.Payment.Events.EventHandlers
{
    /// <summary>
    /// Invalidates the local Fatourati secret-key cache when MerchantConfiguration
    /// notifies that a key was created / updated / deleted.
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
                "Invalidated Fatourati key cache for ({Aquereur}/{TypeCanal}/{ModeID}) — change={ChangeType}",
                eventData.AquereurID, eventData.TypeCanal, eventData.ModeID, eventData.ChangeType);
        }
    }
}
