using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using CMIBills.Notification.Config;
using CMIBills.Notification.Contracts;
using CMIBills.Notification.Data;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Application.Services;

namespace CMIBills.Notification.Services;

[RemoteService(isEnabled:false)]
public class NotificationSender :ApplicationService, INotificationSender
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IRepository<UserNotificationSettings, Guid> _userNotificationSettingsRepository;
    private readonly ILogger<NotificationSender> _logger;
    private readonly NtfyServerOptions _ntfyOptions;
    private const int MaxRetryAttempts = 3;
    private const int RetryDelayMs = 1000;

    public NotificationSender(
        IHttpClientFactory httpClientFactory,
        IRepository<UserNotificationSettings, Guid> userNotificationSettingsRepository,
        ILogger<NotificationSender> logger,
        IOptions<NtfyServerOptions> ntfyOptions)
    {
        _httpClientFactory = httpClientFactory;
        _userNotificationSettingsRepository = userNotificationSettingsRepository;
        _logger = logger;
        _ntfyOptions = ntfyOptions.Value;
    }

    public async Task<bool> SendNotificationAsync(string ntfyUri, string title, string message, 
        NotificationType type = NotificationType.Text, string? imageUrl = null, string? externalLink = null)
    {
        for (int attempt = 1; attempt <= MaxRetryAttempts; attempt++)
        {
            try
            {
                var httpClient = _httpClientFactory.CreateClient();

                if (_ntfyOptions.EnableAuth && !string.IsNullOrEmpty(_ntfyOptions.Username) && !string.IsNullOrEmpty(_ntfyOptions.Password))
                {
                    var credentials = Convert.ToBase64String(
                        Encoding.UTF8.GetBytes($"{_ntfyOptions.Username}:{_ntfyOptions.Password}"));
                    httpClient.DefaultRequestHeaders.Authorization =
                        new AuthenticationHeaderValue("Basic", credentials);
                }

                // Prepare notification data based on type
                var notificationData = new
                {
                    title = title,
                    message = message,
                    type = type.ToString().ToLower(),
                    image_url = imageUrl,
                    external_link = externalLink,
                    timestamp = DateTime.UtcNow
                };

                var jsonContent = JsonSerializer.Serialize(notificationData);
                var content = new StringContent(jsonContent, Encoding.UTF8, "application/json");

                _logger.LogInformation("Sending {NotificationType} notification to {NtfyUri}: {Title} (Attempt {Attempt}/{MaxAttempts})", 
                    type, ntfyUri, title, attempt, MaxRetryAttempts);

                var response = await httpClient.PostAsync(ntfyUri, content);
                
                if (response.IsSuccessStatusCode)
                {
                    _logger.LogInformation("Notification sent successfully to {NtfyUri}", ntfyUri);
                    return true;
                }
                else
                {
                    _logger.LogWarning("Failed to send notification to {NtfyUri}. Status: {StatusCode} (Attempt {Attempt}/{MaxAttempts})", 
                        ntfyUri, response.StatusCode, attempt, MaxRetryAttempts);
                    
                    if (attempt < MaxRetryAttempts)
                    {
                        await Task.Delay(RetryDelayMs * attempt); // Exponential backoff
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending notification to {NtfyUri} (Attempt {Attempt}/{MaxAttempts})", ntfyUri, attempt, MaxRetryAttempts);
                
                if (attempt < MaxRetryAttempts)
                {
                    await Task.Delay(RetryDelayMs * attempt);
                }
            }
        }
        
        _logger.LogError("Failed to send notification to {NtfyUri} after {MaxAttempts} attempts", ntfyUri, MaxRetryAttempts);
        return false;
    }

    public async Task<bool> SendNotificationToUserAsync(string userId, string title, string message, 
        NotificationType type = NotificationType.Text, string? imageUrl = null, string? externalLink = null)
    {
        try
        {
            var userSettings = await _userNotificationSettingsRepository.FirstOrDefaultAsync(x => 
                x.UserId == userId && x.IsActive);

            if (userSettings == null)
            {
                _logger.LogWarning("No active notification settings found for user {UserId}", userId);
                return false;
            }

            // Handle deferred notifications (UC-NOTIF-004)
            if (type == NotificationType.Deferred)
            {
                _logger.LogInformation("Storing deferred notification for user {UserId}: {Title}", userId, title);
                // TODO: Implement deferred notification storage and processing
                return true;
            }

            return await SendNotificationAsync(userSettings.NtfyUri, title, message, type, imageUrl, externalLink);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending notification to user {UserId}", userId);
            return false;
        }
    }

    public async Task<bool> SendNotificationAsync(string ntfyUri, string title, string message)
    {
        return await SendNotificationAsync(ntfyUri, title, message, NotificationType.Text);
    }

    public async Task<bool> SendNotificationToUserAsync(string userId, string title, string message)
    {
        return await SendNotificationToUserAsync(userId, title, message, NotificationType.Text);
    }

    /// <summary>
    /// Obtient l'URL complète pour un topic donné
    /// </summary>
    /// <param name="topic">Nom du topic</param>
    /// <returns>URL complète du topic</returns>
    public string GetTopicUrl(string topic)
    {
        return $"{_ntfyOptions.BaseUrl.TrimEnd('/')}/{topic}";
    }

    /// <summary>
    /// Obtient l'URL du topic par défaut
    /// </summary>
    /// <returns>URL du topic par défaut</returns>
    public string GetDefaultTopicUrl()
    {
        return GetTopicUrl(_ntfyOptions.DefaultTopic);
    }
} 