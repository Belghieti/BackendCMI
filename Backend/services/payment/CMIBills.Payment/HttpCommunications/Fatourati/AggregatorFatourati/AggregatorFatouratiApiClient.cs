using CMIBills.Payment;
using CMIBills.Payment.Services.Dtos.HttpCommunications.Fatourati;
using CMIBills.Payment.Services.Dtos.HttpCommunications.FatouratiAggregator;
using CMIBills.Payment.Services.FatouratiApiClients;
using Org.BouncyCastle.Asn1.Ocsp;
using Prometheus;
using System.Net.Http.Headers;
using System.Text.Json;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Microsoft.Extensions.Localization;
using CMIBills.Payment.Localization;

namespace CMIBills.Payment.HttpCommunications.Fatourati.AggregatorFatourati
{


    [RemoteService(IsEnabled = false)]
    public class AggregatorFatouratiApiClient : ApplicationService, IAggregatorFatouratiApiClient
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly string _baseUrl;
        private readonly IAggregatorFatouratiTokenService _tokenService;
        private readonly IConfiguration _configuration;
        private readonly IStringLocalizer<PaymentResource> _localizer;
        private readonly JsonSerializerOptions _jsonSerializerOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
        };

        public AggregatorFatouratiApiClient(
            IHttpClientFactory httpClientFactory,
            IConfiguration configuration,
            IAggregatorFatouratiTokenService tokenService,
            IStringLocalizer<PaymentResource> localizer)
        {
            _httpClientFactory = httpClientFactory;
            _baseUrl = configuration["RemoteServices:FatouratiAggregator:BaseUrl"];
            _tokenService = tokenService;
            _configuration = configuration;
            _localizer = localizer;
        }

        /// <summary>
        /// Retrieves the last generated token for a specific TPE in TPE_PUSH mode
        /// </summary>
        /// <param name="pdvCode">Point of Sale code</param>
        /// <param name="terminalId">Terminal ID</param>
        /// <param name="serialNumber">Serial number (optional)</param>
        /// <returns>The last generated token information</returns>
        public async Task<LastTokenResponseDto> GetLastTokenAsync(string pdvCode, long terminalId, string serialNumber = null)
        {
            // Validate required parameters
            if (string.IsNullOrWhiteSpace(pdvCode))
            {
                Logger.LogWarning(_localizer["Log:Aggregator:PdvCodeRequired"]);
                throw new BusinessException(
                    code: PaymentErrorCodes.AGGREGATOR_PDV_CODE_REQUIRED,
                    message: _localizer["Aggregator:PdvCodeRequired"]);
            }

            if (terminalId <= 0)
            {
                Logger.LogWarning(_localizer["Log:Aggregator:InvalidTerminalId"], terminalId);
                throw new BusinessException(
                    code: PaymentErrorCodes.AGGREGATOR_INVALID_TERMINAL_ID,
                    message: _localizer["Aggregator:InvalidTerminalId", terminalId]);
            }


            if (_configuration.GetValue<bool>("RemoteServices:FatouratiAggregator:IsMockEnabled"))
                return FatouratiMocks.GetLastTokenMock(pdvCode, terminalId, serialNumber);

            var client = _httpClientFactory.CreateClient("FatouratiAggregator");

            // Get authentication token dynamically
            string authToken;
            try
            {
                authToken = await _tokenService.GetAccessTokenAsync();

                if (string.IsNullOrWhiteSpace(authToken))
                {
                    Logger.LogWarning(_localizer["Log:Aggregator:AuthTokenMissing"]);
                    throw new BusinessException(
                        code: PaymentErrorCodes.AGGREGATOR_AUTH_TOKEN_MISSING,
                        message: _localizer["Aggregator:AuthTokenMissing"]);
                }

            }
            catch (Exception ex)
            {
                Logger.LogError(ex, _localizer["Log:Aggregator:TokenRetrievalFailed"]);
                throw new BusinessException(
                    code: PaymentErrorCodes.AGGREGATOR_TOKEN_RETRIEVAL_FAILED,
                    message: _localizer["Aggregator:TokenRetrievalFailed"]);
            }

            try
            {
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", authToken);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Aggregator: Failed to set Authorization header");
                throw new BusinessException(
                    code: PaymentErrorCodes.AGGREGATOR_HEADER_ASSIGNMENT_FAILED,
                    message: _localizer["Aggregator:HeaderAssignmentFailed"]);
            }

            var endpoint = $"{_baseUrl}/fatourati/tpe-push/last-token";

            // Build query parameters
            var queryParams = new List<string>
                {
                    $"pdvCode={Uri.EscapeDataString(pdvCode)}",
                    $"terminalId={terminalId}"
                };

            if (!string.IsNullOrEmpty(serialNumber))
            {
                queryParams.Add($"serialNumber={Uri.EscapeDataString(serialNumber)}");
            }

            var fullUrl = $"{endpoint}?{string.Join("&", queryParams)}";

            var headers = string.Join("; ", client.DefaultRequestHeaders
                .Select(h => $"{h.Key}=[{string.Join(",", h.Value.Select(v => v == authToken ? "<TOKEN>" : v.ToString()))}]"));

            Logger.LogInformation(_localizer["Log:Aggregator:RetrievingToken"], fullUrl);
            Logger.LogDebug(_localizer["Log:Aggregator:RequestParameters"], pdvCode, terminalId, serialNumber);
            Logger.LogDebug(_localizer["Log:Aggregator:RequestHeaders"], headers);

            try
            {
                var response = await client.GetAsync(fullUrl);

                if (response.IsSuccessStatusCode)
                {
                    var responseContent = await response.Content.ReadAsStringAsync();
                    Logger.LogInformation(_localizer["Log:Aggregator:ResponseBody"], responseContent);
                    var tokenInfo = JsonSerializer.Deserialize<LastTokenResponseDto>(responseContent, _jsonSerializerOptions);
                    Logger.LogInformation(_localizer["Log:Aggregator:TokenRetrievalSuccess"], pdvCode, terminalId);
                    return tokenInfo;
                }

                return await HandleErrorResponse(response, pdvCode, terminalId);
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
            catch (BusinessException)
            {
                // Re-throw business exceptions as-is
                throw;
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, _localizer["Log:Aggregator:UnexpectedError"]);
                throw new BusinessException(
                    code: PaymentErrorCodes.AGGREGATOR_UNEXPECTED_ERROR,
                    message: _localizer["Aggregator:UnexpectedError"]);
            }
        }

        private async Task<LastTokenResponseDto> HandleErrorResponse(HttpResponseMessage response, string pdvCode, long terminalId)
        {
            var errorContent = await response.Content.ReadAsStringAsync();

            switch (response.StatusCode)
            {
                case System.Net.HttpStatusCode.NotFound:
                    Logger.LogWarning(_localizer["Log:Aggregator:TokenNotFound"], pdvCode, terminalId, errorContent);
                    throw new BusinessException(
                        code: PaymentErrorCodes.AGGREGATOR_TOKEN_NOT_FOUND,
                        message: _localizer["Aggregator:TokenNotFound", pdvCode, terminalId]);

                case System.Net.HttpStatusCode.BadRequest:
                    Logger.LogError(_localizer["Log:Aggregator:BadRequest"], errorContent);
                    throw new BusinessException(
                        code: PaymentErrorCodes.AGGREGATOR_BAD_REQUEST,
                        message: _localizer["Aggregator:BadRequest"]);

                case System.Net.HttpStatusCode.Unauthorized:
                    Logger.LogError(_localizer["Log:Aggregator:Unauthorized"]);
                    throw new BusinessException(
                        code: PaymentErrorCodes.AGGREGATOR_UNAUTHORIZED,
                        message: _localizer["Aggregator:Unauthorized"]);

                default:
                    Logger.LogError(_localizer["Log:Aggregator:CommunicationError"], response.StatusCode, errorContent);
                    throw new BusinessException(
                        code: PaymentErrorCodes.AGGREGATOR_COMMUNICATION_ERROR,
                        message: _localizer["Aggregator:CommunicationError"]);
            }
        }
    }
}
