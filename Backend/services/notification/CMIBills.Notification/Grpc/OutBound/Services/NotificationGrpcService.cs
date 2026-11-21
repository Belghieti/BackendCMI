using CMIBills.Notification.Contracts;
using Grpc.Core;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.ObjectMapping;

namespace CMIBills.Notification.Grpc.OutBound.Services
{
    // TODO Phase 3: secure gRPC (F-37)
    [AllowAnonymous]
    public class NotificationGrpcService : NotificationPublic.NotificationPublicBase
    {
        private readonly INotificationAppService _notificationAppService;
        private readonly IObjectMapper _objectMapper;
        private readonly ILogger<NotificationGrpcService> _logger;

        public NotificationGrpcService(
            INotificationAppService notificationAppService,
            IObjectMapper objectMapper,
            ILogger<NotificationGrpcService> logger)
        {
            _notificationAppService = notificationAppService;
            _objectMapper = objectMapper;
            _logger = logger;
        }

        public override async Task<UserNotificationSettingsResponse> CreateUserNotificationSettings(
            CreateUserNotificationSettingsRequest request,
            ServerCallContext context)
        {
            try
            {
                _logger.LogInformation("Creating user notification settings for user: {UserId}", request.UserId);

                var dto = _objectMapper.Map<CreateUserNotificationSettingsRequest, CreateUserNotificationSettingsDto>(request);
                var result = await _notificationAppService.CreateUserNotificationSettingsAsync(dto);
                var response = _objectMapper.Map<UserNotificationSettingsDto, UserNotificationSettingsResponse>(result);

                _logger.LogInformation("Successfully created notification settings with ID: {Id}", response.Id);
                return response;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating user notification settings for user: {UserId}", request.UserId);
                throw new RpcException(new Status(StatusCode.Internal, $"Error creating notification settings: {ex.Message}"));
            }
        }

        public override async Task<UserNotificationSettingsResponse> UpdateUserNotificationSettings(
            UpdateUserNotificationSettingsRequest request,
            ServerCallContext context)
        {
            try
            {
                _logger.LogInformation("Updating user notification settings with ID: {Id}", request.Id);

                if (!Guid.TryParse(request.Id, out var id))
                {
                    throw new RpcException(new Status(StatusCode.InvalidArgument, "Invalid ID format"));
                }

                var dto = _objectMapper.Map<UpdateUserNotificationSettingsRequest, UpdateUserNotificationSettingsDto>(request);
                var result = await _notificationAppService.UpdateUserNotificationSettingsAsync(id, dto);
                var response = _objectMapper.Map<UserNotificationSettingsDto, UserNotificationSettingsResponse>(result);

                _logger.LogInformation("Successfully updated notification settings with ID: {Id}", response.Id);
                return response;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating user notification settings with ID: {Id}", request.Id);
                throw new RpcException(new Status(StatusCode.Internal, $"Error updating notification settings: {ex.Message}"));
            }
        }

        public override async Task<DeleteUserNotificationSettingsResponse> DeleteUserNotificationSettings(
            DeleteUserNotificationSettingsRequest request,
            ServerCallContext context)
        {
            try
            {
                _logger.LogInformation("Deleting user notification settings with ID: {Id}", request.Id);

                if (!Guid.TryParse(request.Id, out var id))
                {
                    throw new RpcException(new Status(StatusCode.InvalidArgument, "Invalid ID format"));
                }

                await _notificationAppService.DeleteUserNotificationSettingsAsync(id);

                _logger.LogInformation("Successfully deleted notification settings with ID: {Id}", request.Id);
                return new DeleteUserNotificationSettingsResponse { Success = true };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting user notification settings with ID: {Id}", request.Id);
                throw new RpcException(new Status(StatusCode.Internal, $"Error deleting notification settings: {ex.Message}"));
            }
        }

        public override async Task<UserNotificationSettingsResponse> GetUserNotificationSettings(
            GetUserNotificationSettingsRequest request,
            ServerCallContext context)
        {
            try
            {
                _logger.LogInformation("Getting user notification settings with ID: {Id}", request.UserId);

                // You'll need to add this method to INotificationAppService
                var result = await _notificationAppService.GetUserNotificationSettingsByUserIdAsync(request.UserId);

                if (result == null)
                {
                    throw new RpcException(new Status(StatusCode.NotFound, $"Notification settings with ID {request.UserId} not found"));
                }

                var response = _objectMapper.Map<UserNotificationSettingsDto, UserNotificationSettingsResponse>(result);

                _logger.LogInformation("Successfully retrieved notification settings with ID: {Id}", response.Id);
                return response;
            }
            catch (RpcException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting user notification settings with ID: {Id}", request.UserId);
                throw new RpcException(new Status(StatusCode.Internal, $"Error retrieving notification settings: {ex.Message}"));
            }
        }

        public override async Task<UserNotificationSettingsListResponse> GetUserNotificationSettingsList(
            GetUserNotificationSettingsListRequest request,
            ServerCallContext context)
        {
            try
            {
                _logger.LogInformation("Getting user notification settings list");

                var input = _objectMapper.Map<GetUserNotificationSettingsListRequest, GetUserNotificationSettingsInput>(request);
                var result = await _notificationAppService.GetUserNotificationSettingsAsync(input);

                var response = new UserNotificationSettingsListResponse
                {
                    TotalCount = (int)result.TotalCount
                };

                foreach (var item in result.Items)
                {
                    var mappedItem = _objectMapper.Map<UserNotificationSettingsDto, UserNotificationSettingsResponse>(item);
                    response.Items.Add(mappedItem);
                }

                _logger.LogInformation("Successfully retrieved {Count} notification settings", response.Items.Count);
                return response;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting user notification settings list");
                throw new RpcException(new Status(StatusCode.Internal, $"Error retrieving notification settings list: {ex.Message}"));
            }
        }

        public override async Task<SendNotificationResponse> SendNotification(
            SendNotificationRequest request,
            ServerCallContext context)
        {
            try
            {
                _logger.LogInformation("Sending notification to user: {UserId}", request.UserId);

                var dto = _objectMapper.Map<SendNotificationRequest, SendNotificationDto>(request);
                var success = await _notificationAppService.SendNotificationAsync(dto);

                var response = new SendNotificationResponse
                {
                    Success = success,
                    Message = success ? "Notification sent successfully" : "Failed to send notification"
                };

                _logger.LogInformation("Notification send result for user {UserId}: {Success}", request.UserId, success);
                return response;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending notification to user: {UserId}", request.UserId);
                throw new RpcException(new Status(StatusCode.Internal, $"Error sending notification: {ex.Message}"));
            }
        }
    }
}
