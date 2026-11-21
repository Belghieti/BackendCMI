using CMIBills.Payment.Services.Dtos.HttpCommunications.Notifications;
using CMIBills.Payment.Services.NotificationApiClients;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json; 
using System.Threading.Tasks;
using Volo.Abp;
using Volo.Abp.Application.Services;

namespace CMIBills.Payment.HttpCommunications.Notification
{
    [RemoteService(IsEnabled = false)]
    public class NotificationApiClient : ApplicationService, INotificationApiClient
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly string _notificationUrl;
        private readonly ILogger<NotificationApiClient> _logger;
        private readonly bool _isMockEnabled;
        private readonly string _internalApiKey;

        private const string InternalApiKeyHeader = "X-Internal-Api-Key";

        private readonly JsonSerializerOptions _jsonSerializerOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
        };

        public NotificationApiClient(
            IHttpClientFactory httpClientFactory,
            IConfiguration configuration,
            ILogger<NotificationApiClient> logger)
        {
            _httpClientFactory = httpClientFactory;
            _notificationUrl = configuration["RemoteServices:NotificationService:BaseUrl"] + "/send/text";
            _isMockEnabled = configuration.GetValue<bool>("RemoteServices:NotificationService:IsMockEnabled");
            _internalApiKey = configuration["RemoteServices:NotificationService:InternalApiKey"];
            _logger = logger;
        }

        // E7/S7.2 — UserId is the ntfy topic, and the topic belongs to the BOX (ADR-002). Every method
        // below therefore addresses `hostTerminalId`, which the CALLER resolved: for a standalone
        // terminal it is the terminal's own actor id (unchanged behaviour), for a hosted merchant it is
        // the host it stands on. Which merchant the message is for is in the payload, not the address.
        // No lookup happens in this class — see INotificationApiClient for why.

        // Implementation for the full payment push
        public async Task PushPaymentAsync(string hostTerminalId, TpePaymentPushPayload payload)
        {
            var serializedPayload = JsonSerializer.Serialize(payload, _jsonSerializerOptions);

            // 🔍 Log the payload for debugging
            _logger.LogInformation(
                "Pushing payment to host {HostTerminalId} for terminal {TerminalCode} / PDV {PdvCode}: {Payload}",
                hostTerminalId, payload?.TerminalCode, payload?.PdvCode, serializedPayload);

            var notificationRequest = new SendNotificationRequestDto
            {
                UserId = hostTerminalId,
                Title = "Nouvelle Payment",
                Message = serializedPayload
            };

            await SendNotificationAsync(notificationRequest);
        }


        // Implementation for requesting method selection
        public async Task RequestPaymentMethodSelectionAsync(string hostTerminalId, TpeMethodSelectPayload payload)
        {
            var notificationRequest = new SendNotificationRequestDto
            {
                UserId = hostTerminalId,
                Title = "Sélectionner une méthode de paiement",
                // Serialize our method selection payload into the generic 'message' field
                Message = JsonSerializer.Serialize(payload, _jsonSerializerOptions)
            };

            await SendNotificationAsync(notificationRequest);
        }


        public async Task PushPaymentStatusAsync(string hostTerminalId, TpePaymentStatusPushPayload payload)
        {
            var notificationRequest = new SendNotificationRequestDto
            {
                UserId = hostTerminalId,
                Title = "Payment attus updated",
                // Serialize our method selection payload into the generic 'message' field
                Message = JsonSerializer.Serialize(payload, _jsonSerializerOptions)
            };

            await SendNotificationAsync(notificationRequest);
        }

        public async Task PushCancellationRequestAsync(string hostTerminalId, TpeCancellationPushPayload payload)
        {
            var notificationRequest = new SendNotificationRequestDto
            {
                UserId = hostTerminalId,
                Title = "Cancellation request",
                Message = JsonSerializer.Serialize(payload, _jsonSerializerOptions)
            };

            await SendNotificationAsync(notificationRequest);
        }

        // A private helper method to handle the actual HTTP call
        private async Task SendNotificationAsync(SendNotificationRequestDto notificationRequest)
        {
            if (_isMockEnabled)
            {
                Logger.LogInformation(
                    "--- MOCK NOTIFICATION: Simulating notification send to UserId: {UserId}. Title: '{Title}'. Message: {Message}",
                    notificationRequest.UserId,
                    notificationRequest.Title,
                    notificationRequest.Message);
                await Task.Delay(50);
                return;
            }

            // --- REAL IMPLEMENTATION ---
            var client = _httpClientFactory.CreateClient("NotificationService");

            // Internal service-to-service credential consumed by Notification's ServiceApiKey scheme.
            // Applies to every send path (all funnel through this helper).
            if (!string.IsNullOrEmpty(_internalApiKey))
            {
                client.DefaultRequestHeaders.Remove(InternalApiKeyHeader);
                client.DefaultRequestHeaders.Add(InternalApiKeyHeader, _internalApiKey);
            }

            Logger.LogInformation("Sending notification to {Url}", _notificationUrl);
            Logger.LogDebug("Notification payload: {@Payload}", notificationRequest);

            var response = await client.PostAsJsonAsync(_notificationUrl, notificationRequest, _jsonSerializerOptions);

            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                Logger.LogError("Failed to send notification. Status: {StatusCode}, Response: {ErrorContent}", response.StatusCode, errorContent);
                throw new UserFriendlyException("Error communicating with the notification service.");
            }

            Logger.LogInformation("Successfully sent notification to UserId: {UserId}", notificationRequest.UserId);
        }
    }
}