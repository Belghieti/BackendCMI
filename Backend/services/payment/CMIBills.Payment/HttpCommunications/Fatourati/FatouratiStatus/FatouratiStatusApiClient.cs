using CMIBills.Payment;
using CMIBills.Payment.Services.Dtos.HttpCommunications.FatouratiStatus;
using CMIBills.Payment.Services.FatouratiApiClients;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Microsoft.Extensions.Localization;
using CMIBills.Payment.Localization;

namespace CMIBills.Payment.HttpCommunications.Fatourati.FatouratiStatus
{
    [RemoteService(IsEnabled = false)]
    public class FatouratiStatusApiClient : ApplicationService, IFatouratiStatusApiClient
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly string _baseUrl;
        private readonly IFatouratiStatusTokenService _tokenService;
        private readonly IConfiguration _configuration;
        private readonly IStringLocalizer<PaymentResource> _localizer;

        private readonly JsonSerializerOptions _jsonSerializerOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
        };

        public FatouratiStatusApiClient(
            IHttpClientFactory httpClientFactory,
            IConfiguration configuration,
            IFatouratiStatusTokenService tokenService,
            IStringLocalizer<PaymentResource> localizer)
        {
            _httpClientFactory = httpClientFactory;
            _baseUrl = configuration["RemoteServices:FatouratiStatus:BaseUrl"];
            _tokenService = tokenService;
            _configuration = configuration;
            _localizer = localizer;
        }

        /// <summary>
        /// Consults the status of a Fatourati transaction
        /// </summary>
        /// <param name="refTxFatourati">Transaction number (12 characters)</param>
        /// <param name="refTxSysPmt">Payment system number (max 50 characters)</param>
        /// <returns>Transaction status information</returns>
        public async Task<TransactionStatusResponseDto> ConsultTransactionStatusAsync(
            string refTxFatourati,
            string refTxSysPmt)
        {
            // Validate required parameters
            if (string.IsNullOrWhiteSpace(refTxFatourati))
            {
                Logger.LogWarning(_localizer["Log:FatouratiStatus:RefTxFatouratiRequired"]);
                throw new BusinessException(
                    code: PaymentErrorCodes.FATOURATI_STATUS_REF_TX_FATOURATI_REQUIRED,
                    message: _localizer["FatouratiStatus:RefTxFatouratiRequired"]);
            }

            if (refTxFatourati.Length != 12)
            {
                Logger.LogWarning(_localizer["Log:FatouratiStatus:InvalidRefTxFatouratiLength"], refTxFatourati.Length);
                throw new BusinessException(
                    code: PaymentErrorCodes.FATOURATI_STATUS_INVALID_REF_TX_FATOURATI_LENGTH,
                    message: _localizer["FatouratiStatus:InvalidRefTxFatouratiLength"]);
            }

            if (string.IsNullOrWhiteSpace(refTxSysPmt))
            {
                Logger.LogWarning(_localizer["Log:FatouratiStatus:RefTxSysPmtRequired"]);
                throw new BusinessException(
                    code: PaymentErrorCodes.FATOURATI_STATUS_REF_TX_SYS_PMT_REQUIRED,
                    message: _localizer["FatouratiStatus:RefTxSysPmtRequired"]);
            }

            if (refTxSysPmt.Length > 50)
            {
                Logger.LogWarning(_localizer["Log:FatouratiStatus:RefTxSysPmtTooLong"], refTxSysPmt.Length);
                throw new BusinessException(
                    code: PaymentErrorCodes.FATOURATI_STATUS_REF_TX_SYS_PMT_TOO_LONG,
                    message: _localizer["FatouratiStatus:RefTxSysPmtTooLong"]);
            }

            // Check if mock is enabled
            if (_configuration.GetValue<bool>("RemoteServices:FatouratiStatus:IsMockEnabled"))
                return FatouratiMocks.GetTransactionStatusMock(refTxFatourati, refTxSysPmt);

            var client = _httpClientFactory.CreateClient("FatouratiStatus");

            // Get authentication token dynamically
            string authToken;
            try
            {
                authToken = await _tokenService.GetAccessTokenAsync();

                if (string.IsNullOrWhiteSpace(authToken))
                {
                    Logger.LogWarning(_localizer["Log:FatouratiStatus:AuthTokenMissing"]);
                    throw new BusinessException(
                        code: PaymentErrorCodes.FATOURATI_STATUS_AUTH_TOKEN_MISSING,
                        message: _localizer["FatouratiStatus:AuthTokenMissing"]);
                }
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, _localizer["Log:FatouratiStatus:TokenRetrievalFailed"]);
                throw new BusinessException(
                    code: PaymentErrorCodes.FATOURATI_STATUS_TOKEN_RETRIEVAL_FAILED,
                    message: _localizer["FatouratiStatus:TokenRetrievalFailed"]);
            }

            try
            {
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", authToken);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "FatouratiStatus: Failed to set Authorization header");
                throw new BusinessException(
                    code: PaymentErrorCodes.FATOURATI_STATUS_HEADER_ASSIGNMENT_FAILED,
                    message: _localizer["FatouratiStatus:HeaderAssignmentFailed"]);
            }

            var endpoint = $"{_baseUrl}/rest/operation/histoperation/consult";

            var requestBody = new
            {
                refTxFatourati = refTxFatourati,
                refTxSysPmt = refTxSysPmt
            };

            var serializedRequestBody = JsonSerializer.Serialize(requestBody, _jsonSerializerOptions);
            Logger.LogInformation(_localizer["Log:FatouratiStatus:ConsultingTransaction"], refTxFatourati, refTxSysPmt);
            Logger.LogDebug(_localizer["Log:FatouratiStatus:RequestEndpoint"], endpoint);
            Logger.LogInformation(_localizer["Log:FatouratiStatus:RequestBody"], serializedRequestBody);

            try
            {
                var content = new StringContent(
                    serializedRequestBody,
                    Encoding.UTF8,
                    "application/json");

                var response = await client.PostAsync(endpoint, content);

                if (response.IsSuccessStatusCode)
                {
                    var responseContent = await response.Content.ReadAsStringAsync();
                    Logger.LogInformation(_localizer["Log:FatouratiStatus:ResponseBody"], responseContent);
                    var statusInfo = JsonSerializer.Deserialize<TransactionStatusResponseDto>(responseContent, _jsonSerializerOptions);
                    Logger.LogInformation(_localizer["Log:FatouratiStatus:ConsultationSuccess"], refTxFatourati);
                    return statusInfo;
                }

                return await HandleErrorResponse(response, refTxFatourati, refTxSysPmt);
            }
            catch (HttpRequestException ex)
            {
                Logger.LogError(ex, _localizer["Log:FatouratiStatus:HttpRequestException"]);
                throw new BusinessException(
                    code: PaymentErrorCodes.FATOURATI_STATUS_CONNECTION_ERROR,
                    message: _localizer["FatouratiStatus:ConnectionError"]);
            }
            catch (TaskCanceledException ex)
            {
                Logger.LogError(ex, _localizer["Log:FatouratiStatus:RequestTimeout"]);
                throw new BusinessException(
                    code: PaymentErrorCodes.FATOURATI_STATUS_REQUEST_TIMEOUT,
                    message: _localizer["FatouratiStatus:RequestTimeout"]);
            }
            catch (BusinessException)
            {
                // Re-throw business exceptions as-is
                throw;
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, _localizer["Log:FatouratiStatus:UnexpectedError"]);
                throw new BusinessException(
                    code: PaymentErrorCodes.FATOURATI_STATUS_UNEXPECTED_ERROR,
                    message: _localizer["FatouratiStatus:UnexpectedError"]);
            }
        }

        private async Task<TransactionStatusResponseDto> HandleErrorResponse(
            HttpResponseMessage response,
            string refTxFatourati,
            string refTxSysPmt)
        {
            var errorContent = await response.Content.ReadAsStringAsync();

            switch (response.StatusCode)
            {
                case System.Net.HttpStatusCode.BadRequest:
                case System.Net.HttpStatusCode.InternalServerError:
                    try
                    {
                        var errorResponse = JsonSerializer.Deserialize<ErrorResponseDto>(errorContent, _jsonSerializerOptions);

                        if (errorResponse != null)
                        {
                            Logger.LogError(_localizer["Log:FatouratiStatus:ApiError"],
                                errorResponse.Code, errorResponse.Message, errorContent);

                            throw new BusinessException(
                                code: errorResponse.Code,
                                message: errorResponse.Message);
                        }
                    }
                    catch (JsonException)
                    {
                        Logger.LogError(_localizer["Log:FatouratiStatus:InvalidErrorFormat"], errorContent);
                    }

                    throw new BusinessException(
                        code: PaymentErrorCodes.FATOURATI_STATUS_VALIDATION_ERROR,
                        message: _localizer["FatouratiStatus:ValidationError"]);

                case System.Net.HttpStatusCode.Unauthorized:
                    Logger.LogError(_localizer["Log:FatouratiStatus:Unauthorized"]);
                    throw new BusinessException(
                        code: PaymentErrorCodes.FATOURATI_STATUS_UNAUTHORIZED,
                        message: _localizer["FatouratiStatus:Unauthorized"]);

                case System.Net.HttpStatusCode.Forbidden:
                    Logger.LogError(_localizer["Log:FatouratiStatus:Forbidden"]);
                    throw new BusinessException(
                        code: PaymentErrorCodes.FATOURATI_STATUS_FORBIDDEN,
                        message: _localizer["FatouratiStatus:Forbidden"]);

                default:
                    Logger.LogError(_localizer["Log:FatouratiStatus:CommunicationError"], response.StatusCode, errorContent);
                    throw new BusinessException(
                        code: PaymentErrorCodes.FATOURATI_STATUS_COMMUNICATION_ERROR,
                        message: _localizer["FatouratiStatus:CommunicationError"]);
            }
        }

        // Internal DTO for error responses
        private class ErrorResponseDto
        {
            public string Code { get; set; }
            public string Statut { get; set; }
            public string Message { get; set; }
        }
    }
}
