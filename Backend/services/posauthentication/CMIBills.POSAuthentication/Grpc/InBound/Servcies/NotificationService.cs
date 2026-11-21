using CMIBills.Notification.Grpc;
using CMIBills.POSAuthentication.Services.Dtos.Notification;
using Grpc.Core;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.ObjectMapping;
using static CMIBills.Notification.Grpc.NotificationPublic;

namespace CMIBills.POSAuthentication.Grpc.InBound.Servcies
{
    [RemoteService(IsEnabled = false)]
    [IntegrationService]
    public class NotificationService : ApplicationService
    {
        private readonly NotificationPublicClient _notificationPublicClient;
        private readonly ILogger<NotificationService> _logger;
        private readonly IObjectMapper _objectMapper;

        public NotificationService(
            NotificationPublicClient notificationPublicClient,
            ILogger<NotificationService> logger,
            IObjectMapper objectMapper)
        {
            _notificationPublicClient = notificationPublicClient;
            _logger = logger;
            _objectMapper = objectMapper;
        }

        public async Task<UserNotificationSettingsDto> CreateUserNotificationSettingsAsync(
            CreateUserNotificationSettingsDto input)
        {
            try
            {
                _logger.LogInformation("Creating notification settings for user: {UserId}", input.UserId);

                if (string.IsNullOrEmpty(input.UserId))
                {
                    _logger.LogWarning("UserId cannot be null or empty");
                    throw new ArgumentException("UserId cannot be null or empty", nameof(input.UserId));
                }

                if (string.IsNullOrEmpty(input.NtfyUri))
                {
                    _logger.LogWarning("NtfyUri cannot be null or empty");
                    throw new ArgumentException("NtfyUri cannot be null or empty", nameof(input.NtfyUri));
                }

                var request = _objectMapper.Map<CreateUserNotificationSettingsDto, CreateUserNotificationSettingsRequest>(input);
                var response = await _notificationPublicClient.CreateUserNotificationSettingsAsync(request);

                if (response == null)
                {
                    _logger.LogWarning("No response received when creating notification settings for user: {UserId}", input.UserId);
                    throw new BusinessException($"Failed to create notification settings for user {input.UserId}");
                }

                var result = _objectMapper.Map<UserNotificationSettingsResponse, UserNotificationSettingsDto>(response);

                _logger.LogInformation("Successfully created notification settings with ID: {Id} for user: {UserId}",
                    result.Id, input.UserId);

                return result;
            }
            catch (RpcException ex)
            {
                _logger.LogError(ex, "gRPC error when creating notification settings for user {UserId}", input.UserId);
                throw new BusinessException($"Failed to create notification settings for user {input.UserId}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while creating notification settings for user: {UserId}", input.UserId);
                throw;
            }
        }

        /// <summary>
        /// MULTI-MERCHANT (S3.6 / ADR-002). Takes away the ntfy topic registered for
        /// <paramref name="userId"/>, if there is one.
        ///
        /// <para>
        /// The counterpart of <see cref="CreateUserNotificationSettingsAsync"/>, and it exists because
        /// a terminal can stop being a box of its own: a standalone terminal that gets attached to a
        /// host becomes one merchant on someone else's hardware and must give its topic up, since the
        /// box holds exactly one WebSocket and it is the host's.
        /// </para>
        ///
        /// <para>
        /// The settings are addressed by USER in the request and by their own id in the delete, which
        /// is why this is a read followed by a delete rather than one call.
        /// </para>
        /// </summary>
        /// <returns>
        /// <c>true</c> when a settings row existed and is now gone, <c>false</c> when the user never
        /// had one - which is the normal answer for a terminal that was created hosted.
        /// </returns>
        /// <exception cref="BusinessException">
        /// The notification service could not be reached, or reported the delete as unsuccessful. It is
        /// NOT thrown for "there was nothing to delete": callers rely on that being an ordinary
        /// <c>false</c> so that removal is idempotent.
        /// </exception>
        public async Task<bool> DeleteUserNotificationSettingsByUserIdAsync(string userId)
        {
            if (string.IsNullOrEmpty(userId))
            {
                _logger.LogWarning("UserId cannot be null or empty");
                throw new ArgumentException("UserId cannot be null or empty", nameof(userId));
            }

            string settingsId;

            try
            {
                var existing = await _notificationPublicClient.GetUserNotificationSettingsAsync(
                    new GetUserNotificationSettingsRequest { UserId = userId });

                settingsId = existing?.Id;
            }
            catch (RpcException ex) when (ex.StatusCode == StatusCode.NotFound)
            {
                _logger.LogInformation("No notification settings registered for user: {UserId}, nothing to remove", userId);
                return false;
            }
            catch (RpcException ex)
            {
                _logger.LogError(ex, "gRPC error when reading notification settings for user {UserId}", userId);
                throw new BusinessException($"Failed to read notification settings for user {userId}");
            }

            if (string.IsNullOrEmpty(settingsId))
            {
                _logger.LogInformation("No notification settings registered for user: {UserId}, nothing to remove", userId);
                return false;
            }

            try
            {
                var response = await _notificationPublicClient.DeleteUserNotificationSettingsAsync(
                    new DeleteUserNotificationSettingsRequest { Id = settingsId });

                if (response == null || !response.Success)
                {
                    _logger.LogWarning("Notification settings {Id} for user {UserId} were not deleted", settingsId, userId);
                    throw new BusinessException($"Failed to delete notification settings for user {userId}");
                }

                _logger.LogInformation("Successfully deleted notification settings {Id} for user: {UserId}", settingsId, userId);
                return true;
            }
            catch (RpcException ex)
            {
                _logger.LogError(ex, "gRPC error when deleting notification settings for user {UserId}", userId);
                throw new BusinessException($"Failed to delete notification settings for user {userId}");
            }
        }
    }
}
