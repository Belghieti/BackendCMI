using System;
using System.Threading.Tasks;
using CMIBills.Notification.Authentication;
using CMIBills.Notification.Contracts;
using CMIBills.Notification.Permissions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;

namespace CMIBills.Notification.Controllers;

[Route("api/notifications")]
[ApiController]
public class NotificationController : ControllerBase
{
    private readonly INotificationAppService _notificationAppService;

    public NotificationController(INotificationAppService notificationAppService)
    {
        _notificationAppService = notificationAppService;
    }

    /// <summary>
    /// Send a notification to a specific user (UC-NOTIF-001)
    /// </summary>
    /// <param name="input">Notification details</param>
    /// <returns>Success status</returns>
    [HttpPost("send")]
    [Authorize(Policy = NotificationInternalServiceRequirement.PolicyName)]
    public async Task<IActionResult> SendNotification([FromBody] SendNotificationDto input)
    {
        var result = await _notificationAppService.SendNotificationAsync(input);
        return Ok(new { success = result });
    }

    /// <summary>
    /// Send a text notification to a specific user (UC-NOTIF-001)
    /// </summary>
    /// <param name="input">Text notification details</param>
    /// <returns>Success status</returns>
    [HttpPost("send/text")]
    [Authorize(Policy = NotificationInternalServiceRequirement.PolicyName)]
    public async Task<IActionResult> SendTextNotification([FromBody] SendNotificationDto input)
    {
        var result = await _notificationAppService.SendTextNotificationAsync(input);
        return Ok(new { success = result });
    }

    /// <summary>
    /// Send a notification with image to a specific user (UC-NOTIF-002)
    /// </summary>
    /// <param name="input">Image notification details</param>
    /// <returns>Success status</returns>
    [HttpPost("send/image")]
    [Authorize(Policy = NotificationInternalServiceRequirement.PolicyName)]
    public async Task<IActionResult> SendImageNotification([FromBody] SendNotificationDto input)
    {
        var result = await _notificationAppService.SendImageNotificationAsync(input);
        return Ok(new { success = result });
    }

    /// <summary>
    /// Send a notification with external link to a specific user (UC-NOTIF-003)
    /// </summary>
    /// <param name="input">Link notification details</param>
    /// <returns>Success status</returns>
    [HttpPost("send/link")]
    [Authorize(Policy = NotificationInternalServiceRequirement.PolicyName)]
    public async Task<IActionResult> SendLinkNotification([FromBody] SendNotificationDto input)
    {
        var result = await _notificationAppService.SendLinkNotificationAsync(input);
        return Ok(new { success = result });
    }

    /// <summary>
    /// Send a deferred notification to a specific user (UC-NOTIF-004)
    /// </summary>
    /// <param name="input">Deferred notification details</param>
    /// <returns>Success status</returns>
    [HttpPost("send/deferred")]
    [Authorize(Policy = NotificationInternalServiceRequirement.PolicyName)]
    public async Task<IActionResult> SendDeferredNotification([FromBody] SendNotificationDto input)
    {
        var result = await _notificationAppService.SendDeferredNotificationAsync(input);
        return Ok(new { success = result });
    }

    /// <summary>
    /// Send a test notification to the default topic
    /// </summary>
    /// <returns>Success status</returns>
    [HttpPost("test")]
    [Authorize(NotificationPermissions.Admin)]
    public async Task<IActionResult> SendTestNotification()
    {
        var result = await _notificationAppService.SendTestNotificationAsync();
        return Ok(new { success = result });
    }

    /// <summary>
    /// Register a user's notification URI for push notifications
    /// </summary>
    /// <param name="input">User notification settings</param>
    /// <returns>Created notification settings</returns>
    [HttpPost("register-uri")]
    [Authorize(NotificationPermissions.Settings)]
    public async Task<IActionResult> RegisterNotificationUri([FromBody] CreateUserNotificationSettingsDto input)
    {
        var result = await _notificationAppService.CreateUserNotificationSettingsAsync(input);
        return CreatedAtAction(nameof(GetUserNotificationSettings), new { id = result.Id }, result);
    }

    /// <summary>
    /// Get user notification settings
    /// </summary>
    /// <param name="input">Query parameters</param>
    /// <returns>Paged list of user notification settings</returns>
    [HttpGet("settings")]
    [Authorize(NotificationPermissions.Settings)]
    public async Task<IActionResult> GetUserNotificationSettings([FromQuery] GetUserNotificationSettingsInput input)
    {
        var result = await _notificationAppService.GetUserNotificationSettingsAsync(input);
        return Ok(result);
    }

    /// <summary>
    /// Update user notification settings
    /// </summary>
    /// <param name="id">Settings ID</param>
    /// <param name="input">Updated settings</param>
    /// <returns>Updated notification settings</returns>
    [HttpPut("settings/{id}")]
    [Authorize(NotificationPermissions.Settings)]
    public async Task<IActionResult> UpdateUserNotificationSettings(Guid id, [FromBody] UpdateUserNotificationSettingsDto input)
    {
        var result = await _notificationAppService.UpdateUserNotificationSettingsAsync(id, input);
        return Ok(result);
    }

    /// <summary>
    /// Delete user notification settings
    /// </summary>
    /// <param name="id">Settings ID</param>
    /// <returns>No content</returns>
    [HttpDelete("settings/{id}")]
    [Authorize(NotificationPermissions.Settings)]
    public async Task<IActionResult> DeleteUserNotificationSettings(Guid id)
    {
        await _notificationAppService.DeleteUserNotificationSettingsAsync(id);
        return NoContent();
    }
} 