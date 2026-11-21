using System;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace CMIBills.Notification.Contracts;

public interface INotificationAppService : IApplicationService
{
    Task<bool> SendNotificationAsync(SendNotificationDto input);
    Task<bool> SendTextNotificationAsync(SendNotificationDto input);
    Task<bool> SendImageNotificationAsync(SendNotificationDto input);
    Task<bool> SendLinkNotificationAsync(SendNotificationDto input);
    Task<bool> SendDeferredNotificationAsync(SendNotificationDto input);
    Task<bool> SendTestNotificationAsync();
    Task<PagedResultDto<UserNotificationSettingsDto>> GetUserNotificationSettingsAsync(GetUserNotificationSettingsInput input);
    Task<UserNotificationSettingsDto> CreateUserNotificationSettingsAsync(CreateUserNotificationSettingsDto input);
    Task<UserNotificationSettingsDto> UpdateUserNotificationSettingsAsync(Guid id, UpdateUserNotificationSettingsDto input);
    Task DeleteUserNotificationSettingsAsync(Guid id);
    Task<UserNotificationSettingsDto> GetUserNotificationSettingsByUserIdAsync(string userId);
} 