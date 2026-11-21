using CMIBills.Payment;
using CMIBills.Payment.Services.Dtos.HttpCommunications.FatouratiAggregator;
using CMIBills.Payment.Services.FatouratiApiClients;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Microsoft.Extensions.Localization;
using CMIBills.Payment.Localization;

namespace CMIBills.Payment.HttpCommunications.Fatourati.AggregatorMerchant
{
    [RemoteService(IsEnabled = false)]
    public class AggregatorMerchantApiClient : ApplicationService, IAggregatorMerchantApiClient
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly string _baseUrl;
        private readonly IAggregatorMerchantTokenService _tokenService;
        private readonly IConfiguration _configuration;
        private readonly IStringLocalizer<PaymentResource> _localizer;

        private readonly JsonSerializerOptions _jsonSerializerOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
        };

        public AggregatorMerchantApiClient(
            IHttpClientFactory httpClientFactory,
            IConfiguration configuration,
            IAggregatorMerchantTokenService tokenService,
            IStringLocalizer<PaymentResource> localizer)
        {
            _httpClientFactory = httpClientFactory;
            _baseUrl = configuration["RemoteServices:FatouratiMerchantAggregator:BaseUrl"];
            _tokenService = tokenService;
            _configuration = configuration;
            _localizer = localizer;
        }

        public async Task<GenerateTokenResponseDto> GeneratePaymentTokenAsync(string merchantCode, string storeCode, GenerateTokenRequestDto request)
        {
            // 1. Validate parameters
            if (string.IsNullOrWhiteSpace(merchantCode))
            {
                throw new BusinessException(
                    code: PaymentErrorCodes.AGGREGATOR_MERCHANT_CODE_REQUIRED,
                    message: "Merchant code must be provided.");
            }
            if (string.IsNullOrWhiteSpace(storeCode))
            {
                throw new BusinessException(
                    code: PaymentErrorCodes.AGGREGATOR_STORE_CODE_REQUIRED,
                    message: "Store code must be provided.");
            }
            if (request == null)
            {
                throw new BusinessException(
                    code: PaymentErrorCodes.AGGREGATOR_REQUEST_PAYLOAD_NULL,
                    message: "Request payload cannot be null.");
            }

            // 2. Check for mock configuration
            if (_configuration.GetValue<bool>("RemoteServices:FatouratiMerchantAggregator:IsMockEnabled"))
            {
                 return FatouratiMocks.GetGenerateTokenMock(merchantCode, storeCode, request);
            }

            // Setup HttpClient and Authentication
            var client = _httpClientFactory.CreateClient("MerchantAggregator");

            var authToken = await _tokenService.GetAccessTokenAsync();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", authToken);

            // Generate signature
            var signature = _tokenService.GenerateSignature(merchantCode, storeCode, request);
            client.DefaultRequestHeaders.Add("x-signature", signature);

            // Build request and make the API call
            var endpoint = $"{_baseUrl}/merchants/{merchantCode}/stores/{storeCode}/token";

            try
            {
                var requestBody = JsonSerializer.Serialize(request, _jsonSerializerOptions);
                Logger.LogInformation(_localizer["Log:Http:RestRequest"], "POST", endpoint, requestBody);

                var response = await client.PostAsJsonAsync(endpoint, request, _jsonSerializerOptions);

                var responseContent = await response.Content.ReadAsStringAsync();
                Logger.LogInformation(_localizer["Log:Http:RestResponse"], (int)response.StatusCode, endpoint, responseContent);

                if (response.IsSuccessStatusCode)
                {
                    var tokenResponse = JsonSerializer.Deserialize<GenerateTokenResponseDto>(responseContent, _jsonSerializerOptions);
                    return tokenResponse;
                }

                // Handle error responses
                return await HandleGenerateTokenErrorResponseAsync(response);
            }
            catch (HttpRequestException ex)
            {
                Logger.LogError(ex, _localizer["Log:Aggregator:HttpRequestException"]);
                throw new BusinessException(
                    code: PaymentErrorCodes.AGGREGATOR_CONNECTION_ERROR,
                    message: _localizer["Aggregator:ConnectionError"]);
            }
            catch (TaskCanceledException ex)
            {
                Logger.LogError(ex, _localizer["Log:Aggregator:RequestTimeout"]);
                throw new BusinessException(
                    code: PaymentErrorCodes.AGGREGATOR_REQUEST_TIMEOUT,
                    message: _localizer["Aggregator:RequestTimeout"]);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, _localizer["Log:Aggregator:UnexpectedError"]);
                throw new BusinessException(
                    code: PaymentErrorCodes.AGGREGATOR_UNEXPECTED_ERROR,
                    message: _localizer["Aggregator:UnexpectedError"]);
            }
        }

        private async Task<GenerateTokenResponseDto> HandleGenerateTokenErrorResponseAsync(HttpResponseMessage response)
        {
            var errorContent = await response.Content.ReadAsStringAsync();
            FatouratiErrorResponseDto errorResponse = null;

            try
            {
                errorResponse = JsonSerializer.Deserialize<FatouratiErrorResponseDto>(errorContent, _jsonSerializerOptions);
            }
            catch (JsonException ex)
            {
                Logger.LogWarning(ex, $"Failed to deserialize the error response from Fatourati API. Content: {errorContent}");
            }

            var errorMessage = errorResponse?.Message ?? "An unknown error occurred.";
            var errorCode = errorResponse?.Code ?? response.StatusCode.ToString();

            Logger.LogError(
                $"Fatourati API returned an error. Status: {response.StatusCode}, Code: {errorCode}, Message: {errorMessage}, Ref: {errorResponse?.Reference}");

            // Throw a business exception with details from the API response
            throw new BusinessException(code: errorCode, message: errorMessage);
        }
    }
}
