using System;
using System.Linq;
using System.Threading.Tasks;
using CMIBills.Notification.Config;
using CMIBills.Notification.Contracts;
using CMIBills.Notification.Data;
using CMIBills.Notification.Localization;
using CMIBills.Notification.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.ObjectMapping;

namespace CMIBills.Notification;

// Kills the anonymous ABP auto-API twin (api/notification/notification/*). In-process callers
// (NotificationController, NotificationGrpcService, NotificationCreationRetryEventHandler) are unaffected.
[RemoteService(false)]
public class NotificationAppService : ApplicationService, INotificationAppService
{
    private readonly INotificationSender _notificationSender;
    private readonly IRepository<UserNotificationSettings, Guid> _userNotificationSettingsRepository;
    private readonly NtfyServerOptions _ntfyOptions;

    public NotificationAppService(
        INotificationSender notificationSender,
        IRepository<UserNotificationSettings, Guid> userNotificationSettingsRepository,
        IOptions<NtfyServerOptions> ntfyOptions)
    {
        LocalizationResource = typeof(NotificationResource);
        ObjectMapperContext = typeof(CMIBillsNotificationModule);

        _notificationSender = notificationSender;
        _userNotificationSettingsRepository = userNotificationSettingsRepository;
        _ntfyOptions = ntfyOptions.Value;
    }

    public async Task<bool> SendNotificationAsync(SendNotificationDto input)
    {
        return await _notificationSender.SendNotificationToUserAsync(
            input.UserId,
            input.Title,
            input.Message,
            input.Type,
            input.ImageUrl,
            input.ExternalLink);
    }

    public async Task<bool> SendTextNotificationAsync(SendNotificationDto input)
    {
        input.Type = NotificationType.Text;
        return await SendNotificationAsync(input);
    }

    public async Task<bool> SendImageNotificationAsync(SendNotificationDto input)
    {
        if (string.IsNullOrEmpty(input.ImageUrl))
        {
            throw new UserFriendlyException("ImageUrl is required for image notifications");
        }

        input.Type = NotificationType.Image;
        return await SendNotificationAsync(input);
    }

    public async Task<bool> SendLinkNotificationAsync(SendNotificationDto input)
    {
        if (string.IsNullOrEmpty(input.ExternalLink))
        {
            throw new UserFriendlyException("ExternalLink is required for link notifications");
        }

        input.Type = NotificationType.Link;
        return await SendNotificationAsync(input);
    }

    public async Task<bool> SendDeferredNotificationAsync(SendNotificationDto input)
    {
        input.Type = NotificationType.Deferred;
        return await SendNotificationAsync(input);
    }

    public async Task<bool> SendTestNotificationAsync()
    {
        // Send test notification to the default topic using configuration
        var testTopicUrl = $"{_ntfyOptions.BaseUrl.TrimEnd('/')}/topic-test";
        return await _notificationSender.SendNotificationAsync(
            testTopicUrl,
            "Test Notification",
            "This is a test notification from CMI Bills Notification Service"
        );
    }

    public async Task<PagedResultDto<UserNotificationSettingsDto>> GetUserNotificationSettingsAsync(GetUserNotificationSettingsInput input)
    {
        var totalCount = await _userNotificationSettingsRepository.GetCountAsync();
        var items = await _userNotificationSettingsRepository.GetListAsync();

        return new PagedResultDto<UserNotificationSettingsDto>
        {
            TotalCount = totalCount,
            Items = ObjectMapper.Map<UserNotificationSettings[], UserNotificationSettingsDto[]>(items.ToArray())
        };
    }

    public async Task<UserNotificationSettingsDto> CreateUserNotificationSettingsAsync(CreateUserNotificationSettingsDto input)
    {
        var entity = new UserNotificationSettings(
            GuidGenerator.Create(),
            input.UserId,
            input.NtfyUri,
            input.IsActive
        );

        var result = await _userNotificationSettingsRepository.InsertAsync(entity);
        return ObjectMapper.Map<UserNotificationSettings, UserNotificationSettingsDto>(result);
    }

    public async Task<UserNotificationSettingsDto> UpdateUserNotificationSettingsAsync(Guid id, UpdateUserNotificationSettingsDto input)
    {
        var entity = await _userNotificationSettingsRepository.GetAsync(id);
        ObjectMapper.Map(input, entity);

        var result = await _userNotificationSettingsRepository.UpdateAsync(entity);
        return ObjectMapper.Map<UserNotificationSettings, UserNotificationSettingsDto>(result);
    }

    public async Task DeleteUserNotificationSettingsAsync(Guid id)
    {
        await _userNotificationSettingsRepository.DeleteAsync(id);
    }

    // <summary>
    /// Get user notification settings by User ID
    /// </summary>
    public async Task<UserNotificationSettingsDto> GetUserNotificationSettingsByUserIdAsync(string userId)
    {
        var query = await _userNotificationSettingsRepository.GetQueryableAsync();
        var entity = query.FirstOrDefault(x => x.UserId == userId);
        
        if (entity == null)
        {
            return null;
        }

        return ObjectMapper.Map<UserNotificationSettings, UserNotificationSettingsDto>(entity);
    }
}