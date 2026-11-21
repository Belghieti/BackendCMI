using CMIBills.Payment;
using CMIBills.Payment.Services.Dtos.HttpCommunications.Fatourati;
using CMIBills.Payment.Services.FatouratiApiClients;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Configuration;
using System.Net.Http.Json;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.Caching;
using Volo.Abp.DependencyInjection;

namespace CMIBills.Payment.HttpCommunications.Fatourati.AggregatorFatourati
{
    [RemoteService(IsEnabled = false)]
    public class AggregatorFatouratiTokenService : ApplicationService, IAggregatorFatouratiTokenService, ITransientDependency
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;
        private readonly IDistributedCache<AggregatorFatouratiTokenCacheItem> _cache;

        public AggregatorFatouratiTokenService(
            IHttpClientFactory httpClientFactory,
            IConfiguration configuration,
            IDistributedCache<AggregatorFatouratiTokenCacheItem> cache)
        {
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
            _cache = cache;
        }

        public async Task<string> GetAccessTokenAsync()
        {
            const string cacheKey = "FatouratiToken";

            // Try to get from cache
            var cacheItem = await _cache.GetAsync(cacheKey);
            if (cacheItem != null && DateTime.UtcNow < cacheItem.Expiry)
            {
                Logger.LogInformation("Using cached Fatourati token (expires at {Expiry})", cacheItem.Expiry);
                return cacheItem.AccessToken;
            }

            // Build token request
            var tokenEndpoint = _configuration["RemoteServices:FatouratiAggregator:TokenEndpoint"];
            var clientId = _configuration["RemoteServices:FatouratiAggregator:ClientId"];
            var clientSecret = _configuration["RemoteServices:FatouratiAggregator:ClientSecret"];

            Logger.LogInformation("Requesting new Fatourati token from {Url}", tokenEndpoint);

            var request = new HttpRequestMessage(HttpMethod.Post, tokenEndpoint)
            {
                Content = new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["grant_type"] = "client_credentials",
                    ["client_id"] = clientId,
                    ["client_secret"] = clientSecret
                })
            };

            var client = _httpClientFactory.CreateClient();

            // Log outgoing request data (safe)
            Logger.LogDebug("Token Request: grant_type=client_credentials, client_id={ClientId}, client_secret=****", clientId);

            var response = await client.SendAsync(request);
            var responseContent = await response.Content.ReadAsStringAsync();

            Logger.LogDebug("Token Response Status: {StatusCode}", response.StatusCode);
            Logger.LogDebug("Token Response Body: {Body}", responseContent);

            if (!response.IsSuccessStatusCode)
            {
                Logger.LogError("Failed to retrieve Fatourati token. Status: {StatusCode}, Body: {Body}",
                    response.StatusCode, responseContent);

                throw new BusinessException(
                    code: PaymentErrorCodes.AGGREGATOR_TOKEN_RETRIEVAL_FAILED,
                    message: "Failed to retrieve access token")
                    .WithData("StatusCode", (int)response.StatusCode)
                    .WithData("Response", responseContent);
            }

            TokenResponse? tokenResponse = null;
            try
            {
                tokenResponse = await response.Content.ReadFromJsonAsync<TokenResponse>();
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Failed to parse token response JSON: {Body}", responseContent);
                throw new BusinessException(
                    code: PaymentErrorCodes.AGGREGATOR_INVALID_TOKEN_RESPONSE_FORMAT,
                    message: "Invalid token response format from Fatourati");
            }

            if (tokenResponse == null || string.IsNullOrWhiteSpace(tokenResponse.AccessToken))
            {
                throw new BusinessException(
                    code: PaymentErrorCodes.AGGREGATOR_EMPTY_TOKEN_RESPONSE,
                    message: "Empty or invalid token response from Fatourati");
            }

            cacheItem = new AggregatorFatouratiTokenCacheItem
            {
                AccessToken = tokenResponse.AccessToken,
                Expiry = DateTime.UtcNow.AddSeconds(tokenResponse.ExpiresIn - 60)
            };

            try
            {
                await _cache.SetAsync(
                    cacheKey,
                    cacheItem,
                    new DistributedCacheEntryOptions
                    {
                        AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(tokenResponse.ExpiresIn - 60)
                    });

                Logger.LogInformation("Cached new Fatourati token (expires at {Expiry})", cacheItem.Expiry);
            }
            catch (Exception ex)
            {
                Logger.LogWarning(ex, "Failed to cache Fatourati token. Continuing without cache.");
            }

            return cacheItem.AccessToken;
        }
    }
}
