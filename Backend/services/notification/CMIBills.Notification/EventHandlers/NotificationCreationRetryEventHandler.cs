using CMIBills.Notification.Contracts;
using CMIBills.Shared.Etos.Notifications;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Uow;

namespace CMIBills.Notification.EventHandlers
{
    public class NotificationCreationRetryEventHandler :
        IDistributedEventHandler<NotificationCreationRetryEvent>,
        ITransientDependency
    {
        private readonly INotificationAppService _notificationSettingsAppService;
        private readonly IDistributedEventBus _eventBus;
        private readonly ILogger<NotificationCreationRetryEventHandler> _logger;
        private readonly IUnitOfWorkManager _unitOfWorkManager;
        private readonly IConfiguration _configuration;

        public NotificationCreationRetryEventHandler(
            INotificationAppService notificationSettingsAppService,
            IDistributedEventBus eventBus,
            ILogger<NotificationCreationRetryEventHandler> logger,
            IUnitOfWorkManager unitOfWorkManager,
            IConfiguration configuration)
        {
            _notificationSettingsAppService = notificationSettingsAppService;
            _eventBus = eventBus;
            _logger = logger;
            _unitOfWorkManager = unitOfWorkManager;
            _configuration = configuration;
        }

        public async Task HandleEventAsync(NotificationCreationRetryEvent eventData)
        {
            var maxRetries = _configuration.GetValue<int>("NotificationRetry:MaxRetries", 5);
            var retryDelaySeconds = _configuration.GetValue<int>("NotificationRetry:RetryDelaySeconds", 30);

            _logger.LogInformation(
                "[NotificationRetryHandler] Processing retry attempt {RetryCount}/{MaxRetries} for Actor {ActorId}",
                eventData.RetryCount + 1,
                maxRetries,
                eventData.ActorId);

            // Check if max retries exceeded
            if (eventData.RetryCount >= maxRetries)
            {
                _logger.LogError(
                    "[NotificationRetryHandler] Max retries exceeded for Actor {ActorId}. Moving to dead-letter.",
                    eventData.ActorId);

                return;
            }

            try
            {
                using var uow = _unitOfWorkManager.Begin(requiresNew: true, isTransactional: true);

                // Check if notification settings already exist
                var existingSettings = await CheckIfNotificationSettingsExistAsync(eventData.ActorId);

                if (existingSettings)
                {
                    _logger.LogInformation(
                        "[NotificationRetryHandler] Notification settings already exist for Actor {ActorId}. Skipping creation.",
                        eventData.ActorId);
                    return;
                }

                // Attempt to create notification settings
                await _notificationSettingsAppService.CreateUserNotificationSettingsAsync(new CreateUserNotificationSettingsDto
                {
                    UserId = eventData.ActorId.ToString(),
                    NtfyUri = eventData.NtfyUri,
                    IsActive = true
                });

                await uow.CompleteAsync();

                _logger.LogInformation(
                    "[NotificationRetryHandler] Successfully created notification settings for Actor {ActorId} on retry {RetryCount}",
                    eventData.ActorId,
                    eventData.RetryCount + 1);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "[NotificationRetryHandler] Retry {RetryCount} failed for Actor {ActorId}. Scheduling next retry.",
                    eventData.RetryCount + 1,
                    eventData.ActorId);

                // Schedule next retry with exponential backoff
                var nextRetryDelay = TimeSpan.FromSeconds(retryDelaySeconds * Math.Pow(2, eventData.RetryCount));

                await Task.Delay(nextRetryDelay);

                // Publish retry event with incremented counter
                await _eventBus.PublishAsync(new NotificationCreationRetryEvent
                {
                    ActorId = eventData.ActorId,
                    NtfyUri = eventData.NtfyUri,
                    RetryCount = eventData.RetryCount + 1
                });
            }
        }

        private async Task<bool> CheckIfNotificationSettingsExistAsync(Guid actorId)
        {
            try
            {
                var settings = await _notificationSettingsAppService.GetUserNotificationSettingsByUserIdAsync(actorId.ToString());
                return settings != null;
            }
            catch
            {
                return false;
            }
        }
    }
}
