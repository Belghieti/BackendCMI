using System;
using CMIBills.POSAuthentication.Events.Etos;
using CMIBills.Shared.Etos.MerchantConfigs;
using CMIBills.Shared.Etos.Notifications;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Uow;

namespace CMIBills.POSAuthentication.Events.EventPublishers
{
    public class TerminalEventPublisher : ITransientDependency
    {
        private readonly IDistributedEventBus _eventBus;
        private readonly IUnitOfWorkManager _unitOfWorkManager;
        private readonly ILogger<TerminalEventPublisher> _logger;

        public TerminalEventPublisher(
            IDistributedEventBus eventBus,
            IUnitOfWorkManager unitOfWorkManager,
            ILogger<TerminalEventPublisher> logger)
        {
            _eventBus = eventBus;
            _unitOfWorkManager = unitOfWorkManager;
            _logger = logger;
        }

        public async Task PublishActorCleanupEventAsync(Guid actorId, string reason)
        {
            try
            {
                _logger.LogWarning("[TerminalEventPublisher] Publishing actor cleanup event for {ActorId}", actorId);

                using (var uow = _unitOfWorkManager.Begin(requiresNew: true, isTransactional: true))
                {
                    await _eventBus.PublishAsync(new ActorCleanupRequiredEvent
                    {
                        ActorId = actorId,
                        Reason = reason
                    });

                    await uow.CompleteAsync();
                }

                _logger.LogInformation("[TerminalEventPublisher] Successfully published actor cleanup event for {ActorId}", actorId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[TerminalEventPublisher] Failed to publish actor cleanup event for {ActorId}", actorId);
            }
        }

        public async Task PublishActorRollbackEventAsync(
            Guid actorId,
            string originalName,
            string originalCode,
            string originalDescription,
            bool originalIsActive)
        {
            try
            {
                _logger.LogWarning("[TerminalEventPublisher] Publishing actor rollback event for {ActorId}", actorId);

                using (var uow = _unitOfWorkManager.Begin(requiresNew: true, isTransactional: true))
                {
                    await _eventBus.PublishAsync(new ActorRollbackRequiredEvent
                    {
                        ActorId = actorId,
                        OriginalName = originalName,
                        OriginalCode = originalCode,
                        OriginalDescription = originalDescription,
                        OriginalIsActive = originalIsActive
                    });

                    await uow.CompleteAsync();
                }

                _logger.LogInformation("[TerminalEventPublisher] Successfully published actor rollback event for {ActorId}", actorId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[TerminalEventPublisher] Failed to publish actor rollback event for {ActorId}", actorId);
            }
        }

        /// <summary>
        /// PART 2: notify MerchantConfiguration that a terminal's own config changed so it can evict that
        /// terminal's cached configuration. Unlike the cleanup/rollback publishers above (which use a
        /// separate requiresNew UoW to fire regardless), this enrolls in the caller's AMBIENT unit of work
        /// so the event is published POST-COMMIT — a rolled-back terminal write emits nothing. Never throws.
        /// </summary>
        public async Task PublishTerminalConfigChangedAsync(Guid terminalId)
        {
            try
            {
                await _eventBus.PublishAsync(new TerminalConfigChangedEto
                {
                    TerminalId = terminalId
                });

                _logger.LogInformation("[TerminalEventPublisher] Queued TerminalConfigChanged event for {TerminalId}", terminalId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[TerminalEventPublisher] Failed to publish TerminalConfigChanged event for {TerminalId}", terminalId);
            }
        }

        public async Task PublishNotificationRetryEventAsync(Guid actorId, string ntfyUri)
        {
            try
            {
                _logger.LogWarning("[TerminalEventPublisher] Publishing notification retry event for {ActorId}", actorId);

                await _eventBus.PublishAsync(new NotificationCreationRetryEvent
                {
                    ActorId = actorId,
                    NtfyUri = ntfyUri,
                    RetryCount = 0
                });

                _logger.LogInformation("[TerminalEventPublisher] Successfully published notification retry event for {ActorId}", actorId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[TerminalEventPublisher] Failed to publish notification retry event for {ActorId}", actorId);
            }
        }
    }
}
