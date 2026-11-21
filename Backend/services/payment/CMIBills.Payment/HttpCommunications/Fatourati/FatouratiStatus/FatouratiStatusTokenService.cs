using CMIBills.Payment;
using CMIBills.Payment.Services.Dtos.HttpCommunications.FatouratiStatus;
using CMIBills.Payment.Services.FatouratiApiClients;
using Microsoft.Extensions.Caching.Distributed;
using System.Text;
using System.Text.Json;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.Caching;
using Volo.Abp.DependencyInjection;

namespace CMIBills.Payment.HttpCommunications.Fatourati.FatouratiStatus
{
    [RemoteService(IsEnabled = false)]
    public class FatouratiStatusTokenService : ApplicationService, IFatouratiStatusTokenService, ITransientDependency
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;
        private readonly IDistributedCache<FatouratiStatusTokenCacheItem> _cache;

        private readonly JsonSerializerOptions _jsonSerializerOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
        };

        public FatouratiStatusTokenService(
            IHttpClientFactory httpClientFactory,
            IConfiguration configuration,
            IDistributedCache<FatouratiStatusTokenCacheItem> cache)
        {
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
            _cache = cache;
        }

        public async Task<string> GetAccessTokenAsync()
        {
            const string cacheKey = "FatouratiStatusToken";

            // Try to get from cache
            var cacheItem = await _cache.GetAsync(cacheKey);
            if (cacheItem != null && DateTime.UtcNow < cacheItem.Expiry)
            {
                Logger.LogInformation("Using cached Fatourati Status token (expires at {Expiry})", cacheItem.Expiry);
                return cacheItem.AccessToken;
            }

            // Build authentication request according to the API spec
            var baseUrl = _configuration["RemoteServices:FatouratiStatus:BaseUrl"];
            var userName = _configuration["RemoteServices:FatouratiStatus:UserName"];
            var password = _configuration["RemoteServices:FatouratiStatus:Password"];

            // Read expiration from config (default to 28800 seconds = 8 hours if missing)
            var tokenExpireInSeconds = _configuration.GetValue<int>("RemoteServices:FatouratiStatus:TokenExpireIn", 28800);

            var authEndpoint = $"{baseUrl}/rest/auth/login";

            Logger.LogInformation("Requesting new Fatourati Status token from {Url}", authEndpoint);

            var authRequest = new
            {
                variables = new
                {
                    captchaResponse = "ignoredcaptcha"
                },
                model = new
                {
                    userName = userName,
                    password = password
                }
            };

            var client = _httpClientFactory.CreateClient("FatouratiStatus");

            var content = new StringContent(
                JsonSerializer.Serialize(authRequest, _jsonSerializerOptions),
                Encoding.UTF8,
                "application/json");

            Logger.LogDebug("Auth Request: userName={UserName}", userName);

            var response = await client.PostAsync(authEndpoint, content);
            var responseContent = await response.Content.ReadAsStringAsync();

            Logger.LogDebug("Auth Response Status: {StatusCode}", response.StatusCode);
            Logger.LogDebug("Auth Response Body: {Body}", responseContent);

            if (!response.IsSuccessStatusCode)
            {
                Logger.LogError("Failed to authenticate with Fatourati Status API. Status: {StatusCode}, Body: {Body}",
                    response.StatusCode, responseContent);

                throw new BusinessException(
                    code: PaymentErrorCodes.FATOURATI_STATUS_AUTH_FAILED,
                    message: "Failed to authenticate with Fatourati Status API")
                    .WithData("StatusCode", (int)response.StatusCode)
                    .WithData("Response", responseContent);
            }

            AuthResponse authResponse = null;
            try
            {
                authResponse = await response.Content.ReadFromJsonAsync<AuthResponse>(_jsonSerializerOptions);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Failed to parse authentication response JSON: {Body}", responseContent);
                throw new BusinessException(
                    code: PaymentErrorCodes.FATOURATI_STATUS_INVALID_AUTH_RESPONSE_FORMAT,
                    message: "Invalid authentication response format from Fatourati Status API");
            }

            if (authResponse == null ||
                authResponse.Status != "INFO" ||
                string.IsNullOrWhiteSpace(authResponse.Complement))
            {
                var errorMessage = authResponse?.Messages?.FirstOrDefault() ?? "Unknown error";
                Logger.LogError("Authentication failed: {Error}", errorMessage);
                throw new BusinessException(
                    code: PaymentErrorCodes.FATOURATI_STATUS_AUTH_FAILED,
                    message: $"Authentication failed: {errorMessage}");
            }

            // Cache the token
            cacheItem = new FatouratiStatusTokenCacheItem
            {
                AccessToken = authResponse.Complement,
                // Apply the config value in Seconds
                Expiry = DateTime.UtcNow.AddSeconds(tokenExpireInSeconds)
            };

            try
            {
                await _cache.SetAsync(
                    cacheKey,
                    cacheItem,
                    new DistributedCacheEntryOptions
                    {
                        // Apply the config value in Seconds
                        AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(tokenExpireInSeconds)
                    });

                Logger.LogInformation("Cached new Fatourati Status token (expires in {Seconds} seconds at {Expiry})",
                    tokenExpireInSeconds, cacheItem.Expiry);
            }
            catch (Exception ex)
            {
                Logger.LogWarning(ex, "Failed to cache Fatourati Status token. Continuing without cache.");
            }

            return cacheItem.AccessToken;
        }

    }
}