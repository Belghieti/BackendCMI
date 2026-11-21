using CMIBills.Payment;
using CMIBills.Payment.Helpers;
using CMIBills.Payment.Services.Dtos.HttpCommunications.Fatourati;
using CMIBills.Payment.Services.Dtos.HttpCommunications.FatouratiAggregator;
using CMIBills.Payment.Services.FatouratiApiClients;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Caching.Distributed;
using System.Security.Cryptography;
using System.Text;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.Caching;
using Volo.Abp.DependencyInjection;

namespace CMIBills.Payment.HttpCommunications.Fatourati.AggregatorMerchant
{
    [RemoteService(IsEnabled = false)]
    public class AggregatorMerchantTokenService : ApplicationService, IAggregatorMerchantTokenService, ITransientDependency
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;
        private readonly IDistributedCache<AggregatorMerchantTokenCacheItem> _cache;

        public AggregatorMerchantTokenService(
            IHttpClientFactory httpClientFactory,
            IConfiguration configuration,
            IDistributedCache<AggregatorMerchantTokenCacheItem> cache)
        {
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
            _cache = cache;
        }

        public async Task<string> GetAccessTokenAsync()
        {
            const string cacheKey = "MerchantToken";

            // Try to get from cache
            var cacheItem = await _cache.GetAsync(cacheKey);
            if (cacheItem != null && DateTime.UtcNow < cacheItem.Expiry)
            {
                Logger.LogInformation("Using cached Merchant token (expires at {Expiry})", cacheItem.Expiry);
                return cacheItem.AccessToken;
            }

            // Build token request
            var tokenEndpoint = _configuration["RemoteServices:FatouratiMerchantAggregator:TokenEndpoint"];
            var clientId = _configuration["RemoteServices:FatouratiMerchantAggregator:ClientId"];
            var clientSecret = _configuration["RemoteServices:FatouratiMerchantAggregator:ClientSecret"];

            Logger.LogInformation("Requesting new Merchant token from {Url}", tokenEndpoint);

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

            Logger.LogDebug("Token Request: grant_type=client_credentials, client_id={ClientId}, client_secret={secret}", clientId, clientSecret);

            var response = await client.SendAsync(request);
            var responseContent = await response.Content.ReadAsStringAsync();

            Logger.LogDebug("Token Response Status: {StatusCode}", response.StatusCode);
            Logger.LogDebug("Token Response Body: {Body}", responseContent);

            if (!response.IsSuccessStatusCode)
            {
                Logger.LogError("Failed to retrieve Merchant token. Status: {StatusCode}, Body: {Body}",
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
                    message: "Invalid token response format from Merchant");
            }

            if (tokenResponse == null || string.IsNullOrWhiteSpace(tokenResponse.AccessToken))
            {
                throw new BusinessException(
                    code: PaymentErrorCodes.AGGREGATOR_EMPTY_TOKEN_RESPONSE,
                    message: "Empty or invalid token response from Merchant");
            }

            cacheItem = new AggregatorMerchantTokenCacheItem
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

                Logger.LogInformation("Cached new Merchant token (expires at {Expiry})", cacheItem.Expiry);
            }
            catch (Exception ex)
            {
                Logger.LogWarning(ex, "Failed to cache Merchant token. Continuing without cache.");
            }

            return cacheItem.AccessToken;
        }


        public string GenerateSignature(string merchantCode, string storeCode, GenerateTokenRequestDto request)
        {

            // Get storeApiKey from configuration
            var storeApiKey = _configuration["RemoteServices:FatouratiMerchantAggregator:StoreApiKey"];
            if (string.IsNullOrWhiteSpace(storeApiKey))
            {
                Logger.LogError("StoreApiKey is not configured in appsettings");
                throw new BusinessException(
                    code: PaymentErrorCodes.AGGREGATOR_STORE_API_KEY_MISSING,
                    message: "StoreApiKey configuration is missing");
            }

            // Format: $totalAmount|$currency|$merchantCode|$store|$orderId|$cachierId|$paymentMode|$isCancellable|$expiryDate|$storeApiKey
            var dataString = BuildSignatureDataString(merchantCode, storeCode, request, storeApiKey);

            Logger.LogDebug("Generating signature for payment token request. OrderId: {OrderId}", request.OrderId);

            // Generate SHA256 hash
            using (var sha256 = SHA256.Create())
            {
                var dataBytes = Encoding.UTF8.GetBytes(dataString);
                var hashBytes = sha256.ComputeHash(dataBytes);
                var signature = BitConverter.ToString(hashBytes).Replace("-", "").ToLowerInvariant();

                Logger.LogDebug("Generated signature: {Signature}", signature);

                return signature;
            }
        }

        private string BuildSignatureDataString(string merchantCode, string storeCode, GenerateTokenRequestDto request, string storeApiKey)
        {
            // Format amount with two decimal places
            var formattedAmount = request.TotalAmount.ToString();
            var isCancellableString = request.isCancellable.ToString().ToLowerInvariant();

            // Build parts list - only include non-null values
            var parts = new List<string>
            {
                formattedAmount,
                request.Currency,
                merchantCode,
                storeCode,
                request.OrderId
            };
            // Add CashierId only if not null (if empty string "", it will be included)
            if (request.CashierId != null)
            {
                parts.Add(request.CashierId);
            }

            parts.Add(request.PaymentMode);
            parts.Add(isCancellableString);

            // Add ExpiryDate only if not null
            if (request.ExpiryDate != null)
            {
                parts.Add(request.ExpiryDate.ToString());
            }

            parts.Add(storeApiKey);

            var dataString = string.Join("|", parts);

            Logger.LogDebug("Built signature data string: {Data}", dataString);

            return dataString;
        }
    }
}
