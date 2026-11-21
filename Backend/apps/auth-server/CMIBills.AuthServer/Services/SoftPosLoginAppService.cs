using CMIBills.AuthServer.Grpc.InBound.Services;
using CMIBills.AuthServer.Services.Dtos;
using CMIBills.POSAuthentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using System.IdentityModel.Tokens.Jwt;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.Data;
using Volo.Abp.Identity;
using Volo.Abp.OpenIddict.Applications;

namespace CMIBills.AuthServer.Services
{
    public class SoftPosLoginAppService : ApplicationService, ISoftPosLoginAppService
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;
        private readonly IIdentityUserRepository _userRepository;
        private readonly IdentityUserManager _userManager;
        private readonly POSAuthenticationService _posAuthService;
        private readonly IClientTypeContext _clientTypeContext;
        private readonly SoftPosClientTypeProvider _clientTypeProvider;
        private readonly IOpenIddictApplicationRepository _openIddictAppRepository;
        private readonly ILogger<SoftPosLoginAppService> _logger;

        public SoftPosLoginAppService(
            IHttpClientFactory httpClientFactory,
            IConfiguration configuration,
            IIdentityUserRepository userRepository,
            IdentityUserManager userManager,
            POSAuthenticationService posAuthService,
            IClientTypeContext clientTypeContext,
            SoftPosClientTypeProvider clientTypeProvider,
            IOpenIddictApplicationRepository openIddictAppRepository,
            ILogger<SoftPosLoginAppService> logger)
        {
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
            _userRepository = userRepository;
            _userManager = userManager;
            _posAuthService = posAuthService;
            _clientTypeContext = clientTypeContext;
            _clientTypeProvider = clientTypeProvider;
            _openIddictAppRepository = openIddictAppRepository;
            _logger = logger;
        }

        public async Task<TerminalLoginResponseDto> LoginAsync(SoftPosLoginRequestDto input)
        {
            Check.NotNullOrWhiteSpace(input.UserName, nameof(input.UserName));
            Check.NotNullOrWhiteSpace(input.Password, nameof(input.Password));
            Check.NotNullOrWhiteSpace(input.DeviceToken, nameof(input.DeviceToken));
            Check.NotNullOrWhiteSpace(input.HardwareFingerprint, nameof(input.HardwareFingerprint));

            // 🔹 Set client type context for conditional authorization (will be used in claims factory)
            _clientTypeContext.CurrentClientType = "SoftPOS";
            _logger.LogInformation("=== SOFTPOS LOGIN === ClientType context SET to '{ClientType}' (Instance: {InstanceId})",
                _clientTypeContext.CurrentClientType, _clientTypeContext.GetHashCode());

            // 🔹 Find user
            var user = await _userRepository.FindByNormalizedUserNameAsync(input.UserName.ToUpperInvariant());
            if (user == null)
                throw new UserFriendlyException("InvalidUserNameOrPassword", "Invalid username or password");

            // 🔹 First login / must change password
            if (user.ShouldChangePasswordOnNextLogin)
            {
                // F-01: require the correct (temp) password BEFORE issuing a reset token (see
                // TerminalLoginAppService) — otherwise the token leaks to anyone who knows the username.
                if (!await _userManager.CheckPasswordAsync(user, input.Password))
                    throw new UserFriendlyException("InvalidUserNameOrPassword", "Invalid username or password");

                var changeToken = await _userManager.GeneratePasswordResetTokenAsync(user);
                return new TerminalLoginResponseDto
                {
                    IsFirstLogin = true,
                    HasAccess = true,
                    ChangePasswordToken = changeToken,
                    UserId = user.Id.ToString()
                };
            }

            // 🔹 Get OpenIddict application from database (only for scopes)
            var appClientId = _configuration["OpenIddict:Applications:CMIBillsApp:ClientId"] ?? "CMIBills_App";
            var openIddictApp = await _openIddictAppRepository.FindByClientIdAsync(appClientId);
            if (openIddictApp == null)
                throw new UserFriendlyException("ClientNotFound", $"OpenIddict application '{appClientId}' not found");

            // Extract scopes from permissions in database (stored as JSON array with "scp:<scope_name>")
            var scopePrefix = "scp:";
            var permissionsStr = openIddictApp.Permissions ?? string.Empty;

            _logger.LogDebug("OpenIddict app Permissions raw: {Permissions}", permissionsStr);

            List<string> appScopes = new();
            try
            {
                // Permissions is stored as a JSON array, parse it
                if (!string.IsNullOrEmpty(permissionsStr))
                {
                    using (var doc = JsonDocument.Parse(permissionsStr))
                    {
                        var root = doc.RootElement;
                        if (root.ValueKind == JsonValueKind.Array)
                        {
                            appScopes = root
                                .EnumerateArray()
                                .Select(elem => elem.GetString() ?? string.Empty)
                                .Where(p => p.StartsWith(scopePrefix, StringComparison.OrdinalIgnoreCase))
                                .Select(p => p.Substring(scopePrefix.Length))
                                .ToList();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to parse Permissions as JSON, treating as empty");
            }

            _logger.LogDebug("Extracted scopes count: {Count}, Scopes: {Scopes}",
                appScopes.Count, string.Join(" ", appScopes));

            var scopes = appScopes.Any() ? string.Join(" ", appScopes) : "offline_access";

            // ClientSecret comes from configuration (encrypted secrets stay in config, not DB)
            var clientSecret = _configuration["OpenIddict:Applications:CMIBillsApp:ClientSecret"];

            // 🔹 Token Request via OpenIddict
            var client = _httpClientFactory.CreateClient();
            var tokenUrl = _configuration["OpenIddict:TokenEndpoint"];

            var clientType = _clientTypeProvider.GetClientType();
            var parameters = new Dictionary<string, string>
            {
                { "grant_type", "password" },
                { "client_id", appClientId },
                { "client_secret", clientSecret },
                { "username", input.UserName },
                { "password", input.Password },
                { "scope", scopes },
                { "client_type", clientType }
            };

            HttpResponseMessage response;
            try
            {
                response = await client.PostAsync(tokenUrl, new FormUrlEncodedContent(parameters));
            }
            catch (Exception ex)
            {
                throw new UserFriendlyException("LoginFailed", "Cannot reach identity server: " + ex.Message);
            }

            var content = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode)
            {
                try
                {
                    var errorDoc = JsonDocument.Parse(content);
                    var errorObj = new
                    {
                        error = errorDoc.RootElement.GetProperty("error").GetString(),
                        error_description = errorDoc.RootElement.TryGetProperty("error_description", out var desc) ? desc.GetString() : null
                    };
                    throw new UserFriendlyException("LoginFailed", JsonSerializer.Serialize(errorObj));
                }
                catch
                {
                    throw new UserFriendlyException("LoginFailed", content);
                }
            }

            var tokenResult = JsonSerializer.Deserialize<TokenResponseDto>(
                content, new JsonSerializerOptions { PropertyNameCaseInsensitive = true }
            );

            // 🔹 Parse JWT to extract terminal codes claim
            var handler = new JwtSecurityTokenHandler();
            var token = handler.ReadJwtToken(tokenResult.AccessToken);

            var terminalCodesClaim = token.Claims.FirstOrDefault(c => c.Type == "user_terminal_codes")?.Value;
            if (string.IsNullOrEmpty(terminalCodesClaim))
                throw new BusinessException("SOFTPOS_NO_TERMINAL_ACCESS")
                    .WithData("UserName", input.UserName);

            // 🔹 Get terminal codes from user's access (use first available terminal)
            var terminalCodes = terminalCodesClaim.Split(',')
                .Select(s => s.Trim())
                .Where(s => !string.IsNullOrEmpty(s))
                .ToList();

            if (!terminalCodes.Any())
                throw new BusinessException("SOFTPOS_NO_TERMINAL_ACCESS")
                    .WithData("UserName", input.UserName);

            // 🔹 Use first terminal from user's access (user is pre-configured in backoffice)
            var terminalCode = terminalCodes.First();
            _logger.LogDebug("SoftPOS login attempt: User={UserName}, TerminalCode={TerminalCode}", input.UserName, terminalCode);

            // 🔹 Get terminal by code via gRPC
            GetTerminalByCodeResponse terminalResponse;
            try
            {
                terminalResponse = await _posAuthService.GetTerminalByCodeAsync(terminalCode);
                _logger.LogDebug("Terminal retrieved: TerminalId={TerminalId}, SerialNumber='{SerialNumber}', Imprint='{Imprint}'",
                    terminalResponse.Id, terminalResponse.SerialNumber, terminalResponse.Imprint);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve terminal by code: {TerminalCode}", terminalCode);
                throw;
            }

            // 🔹 Device binding logic
            bool isFirstDeviceBinding = string.IsNullOrEmpty(terminalResponse.SerialNumber);
            _logger.LogDebug("Device binding check: IsFirstBinding={IsFirstBinding}, IncomingDeviceToken={DeviceToken}",
                isFirstDeviceBinding, input.DeviceToken);

            if (isFirstDeviceBinding)
            {
                // First device binding: store device token and fingerprint hash
                var fingerprintHash = ComputeSha256Hash(input.HardwareFingerprint);
                _logger.LogDebug("First device binding: TerminalId={TerminalId}, DeviceToken={DeviceToken}, FingerprintHash={FingerprintHash}",
                    terminalResponse.Id, input.DeviceToken, fingerprintHash);

                try
                {
                    await _posAuthService.BindDeviceAsync(terminalResponse.Id, input.DeviceToken, fingerprintHash);
                    _logger.LogDebug("Device binding completed successfully for terminal {TerminalId}", terminalResponse.Id);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Device binding failed for terminal {TerminalId}", terminalResponse.Id);
                    throw;
                }
            }
            else if (terminalResponse.SerialNumber != input.DeviceToken)
            {
                // Device mismatch: different device trying to login
                _logger.LogWarning("Device mismatch detected: TerminalCode={TerminalCode}, ExpectedToken={ExpectedToken}, ProvidedToken={ProvidedToken}",
                    terminalCode, terminalResponse.SerialNumber, input.DeviceToken);
                throw new BusinessException("SOFTPOS_DEVICE_MISMATCH")
                    .WithData("TerminalCode", terminalCode)
                    .WithData("ExpectedToken", terminalResponse.SerialNumber)
                    .WithData("ProvidedToken", input.DeviceToken);
            }
            else
            {
                _logger.LogDebug("Device match confirmed: TerminalId={TerminalId}, Token={DeviceToken}",
                    terminalResponse.Id, input.DeviceToken);
            }

            return new TerminalLoginResponseDto
            {
                AccessToken = tokenResult.AccessToken,
                ExpiresIn = tokenResult.ExpiresIn,
                TokenType = tokenResult.TokenType,
                HasAccess = true,
                IsFirstLogin = false
            };
        }

        private string ComputeSha256Hash(string rawData)
        {
            using (var sha256 = SHA256.Create())
            {
                var hashBytes = sha256.ComputeHash(System.Text.Encoding.UTF8.GetBytes(rawData));
                return Convert.ToHexString(hashBytes);
            }
        }
    }
}
