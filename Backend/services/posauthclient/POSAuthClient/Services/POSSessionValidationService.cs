using CMIBills.Authentication.POS.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using POSAuthClient.Models;
using System;
using System.Net.Http;
using System.Threading.Tasks;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.ObjectMapping;
using static IdentityModel.ClaimComparer;

namespace CMIBills.Authentication.POS.Services
{
    [RemoteService(IsEnabled = false)]
    [IntegrationService]
    public class POSSessionValidationService : ApplicationService
    {
    // private readonly POSAuthenticationPublicClient _posAuthenticationGrpcClient;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<POSSessionValidationService> _logger;
        private readonly IObjectMapper _objectMapper;
        private readonly POSAuthenticationServiceOptions _options;

        public POSSessionValidationService(
            // POSAuthenticationPublicClient posAuthenticationGrpcClient,
            ILogger<POSSessionValidationService> logger,
            IObjectMapper objectMapper,
            IHttpClientFactory httpClientFactory,
            IOptions<POSAuthenticationServiceOptions> options)
        {
            // _posAuthenticationGrpcClient = posAuthenticationGrpcClient;
            _logger = logger;
            _objectMapper = objectMapper;
            _httpClientFactory = httpClientFactory;
            _options = options.Value;
        }

        public async Task<SessionValidationResult> ValidateSessionAsync(string terminalId, string sessionToken)
        {
            try
            {
                _logger.LogInformation("Validating session for Terminal: {TerminalId}", terminalId);

                if (string.IsNullOrEmpty(terminalId))
                {
                    _logger.LogWarning("Terminal ID cannot be null or empty");
                    return new SessionValidationResult 
                    { 
                        Success = false, 
                        ErrorCode = "INVALID_TERMINAL_ID",
                        ErrorMessage = "Terminal ID cannot be null or empty" 
                    };
                }

                if (string.IsNullOrEmpty(sessionToken))
                {
                    _logger.LogWarning("Session token cannot be null or empty");
                    return new SessionValidationResult 
                    { 
                        Success = false,
                        ErrorCode = "INVALID_SESSION_TOKEN", 
                        ErrorMessage = "Session token cannot be null or empty" 
                    };
                }

                // --- Old gRPC process (commented) ---
                /*
                var request = new ValidateSessionRequest 
                { 
                    TerminalId = terminalId,
                    SessionToken = sessionToken 
                };
                
                var response = await _posAuthenticationGrpcClient.ValidateSessionAsync(request);

                if (response == null)
                {
                    _logger.LogWarning("No response received for session validation");
                    return new SessionValidationResult 
                    { 
                        Success = false,
                        ErrorCode = "NO_RESPONSE",
                        ErrorMessage = "No response from authentication service" 
                    };
                }

                var result = _objectMapper.Map<ValidateSessionResponse, SessionValidationResult>(response);

                _logger.LogInformation("Session validation completed for Terminal: {TerminalId}, Success: {Success}", terminalId, result.Success);
                return result;
                */

                var path = _options.ValidateSessionPath.Replace("{terminalId}", terminalId);
                var requestUrl = $"{_options.BaseUrl.TrimEnd('/')}{path}";

                // --- New HTTP process ---
                var client = _httpClientFactory.CreateClient();

                //var requestUrl = $"http://192.168.88.132:44347/api/posauthentication/terminals/{terminalId}/validate-session";


                var httpRequest = new System.Net.Http.HttpRequestMessage(System.Net.Http.HttpMethod.Get, requestUrl);
                httpRequest.Headers.Add("Authorization", $"Bearer {sessionToken}");

                var httpResponse = await client.SendAsync(httpRequest);
                if (!httpResponse.IsSuccessStatusCode)
                {
                    _logger.LogWarning("Session validation HTTP call failed: {StatusCode}", httpResponse.StatusCode);
                    return new SessionValidationResult
                    {
                        Success = false,
                        ErrorCode = httpResponse.StatusCode.ToString(),
                        ErrorMessage = await httpResponse.Content.ReadAsStringAsync()
                    };
                }

                var json = await httpResponse.Content.ReadAsStringAsync();
                var result = System.Text.Json.JsonSerializer.Deserialize<SessionValidationResult>(json, new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                _logger.LogInformation("Session validation completed for Terminal: {TerminalId}, Success: {Success}", terminalId, result?.Success);
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while validating session for Terminal: {TerminalId}", terminalId);
                return new SessionValidationResult 
                { 
                    Success = false, 
                    ErrorCode = "VALIDATION_ERROR",
                    ErrorMessage = "Session validation failed due to internal error" 
                };
            }
        }
    }
}
