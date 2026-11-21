using CMIBills.AuthServer.Services.Dtos;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using System.Net.Http;
using System.Text.Json;
using Volo.Abp;
using Volo.Abp.Account.Public.Web.Areas.Account.Controllers.Models;
using Volo.Abp.Application.Services;
using Volo.Abp.Data;
using Volo.Abp.Identity;
using Volo.Abp.OpenIddict.Applications;

namespace CMIBills.AuthServer.Services
{
    


    public class TerminalLoginAppService : ApplicationService, ITerminalLoginAppService
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;
        private readonly IIdentityUserRepository _userRepository;
        private readonly IdentityUserManager _userManager;
        private readonly IClientTypeContext _clientTypeContext;
        private readonly TerminalClientTypeProvider _clientTypeProvider;
        private readonly IOpenIddictApplicationRepository _openIddictAppRepository;
        private readonly ILogger<TerminalLoginAppService> _logger;

        public TerminalLoginAppService(
            IHttpClientFactory httpClientFactory,
            IConfiguration configuration,
            IIdentityUserRepository userRepository,
            IdentityUserManager userManager,
            IClientTypeContext clientTypeContext,
            TerminalClientTypeProvider clientTypeProvider,
            IOpenIddictApplicationRepository openIddictAppRepository,
            ILogger<TerminalLoginAppService> logger)
        {
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
            _userRepository = userRepository;
            _userManager = userManager;
            _clientTypeContext = clientTypeContext;
            _clientTypeProvider = clientTypeProvider;
            _openIddictAppRepository = openIddictAppRepository;
            _logger = logger;
        }

        public async Task<TerminalLoginResponseDto> LoginAsync(TerminalLoginRequestDto input)
        {
            Check.NotNullOrWhiteSpace(input.UserName, nameof(input.UserName));
            Check.NotNullOrWhiteSpace(input.Password, nameof(input.Password));

            // 🔹 Set client type context for conditional authorization (will be used in claims factory)
            _clientTypeContext.CurrentClientType = "ClassicPOS";
            _logger.LogInformation("=== TPE LOGIN === ClientType context SET to '{ClientType}' (Instance: {InstanceId})",
                _clientTypeContext.CurrentClientType, _clientTypeContext.GetHashCode());

            // 🔹 Find user
            var user = await _userRepository.FindByNormalizedUserNameAsync(input.UserName.ToUpperInvariant());
            if (user == null)
                throw new UserFriendlyException("InvalidUserNameOrPassword", "Invalid username or password");

            // 🔹 First login / must change password
            if (user.ShouldChangePasswordOnNextLogin)
            {
                // F-01: require the correct (temp) password BEFORE issuing a reset token. Without this the
                // password is only validated later at the grant — which this branch never reaches — so the
                // reset token would be handed to anyone who knows the username, enabling pre-auth account
                // takeover (the leaked token is redeemable at the stock /api/account/reset-password).
                if (!await _userManager.CheckPasswordAsync(user, input.Password))
                    throw new UserFriendlyException("InvalidUserNameOrPassword", "Invalid username or password");

                // Generate a change password token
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
                // Parse structured error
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

            return new TerminalLoginResponseDto
            {
                AccessToken = tokenResult.AccessToken,
                ExpiresIn = tokenResult.ExpiresIn,
                TokenType = tokenResult.TokenType,
                HasAccess = true,
                IsFirstLogin = false
            };
        }

        public async Task<TerminalResetPasswordResponseDto> ResetPasswordAsync(TerminalResetPasswordDto input)
        {
            Check.NotNullOrWhiteSpace(input.UserId, nameof(input.UserId));
            Check.NotNullOrWhiteSpace(input.OldPassword, nameof(input.OldPassword));
            Check.NotNullOrWhiteSpace(input.NewPassword, nameof(input.NewPassword));

            var user = await _userRepository.FindAsync(Guid.Parse(input.UserId));
            if (user == null)
            {
                throw new UserFriendlyException(L["InvalidUser"]);
            }

            // Check that the provided old password matches the user's current password
            var isOldPasswordCorrect = await _userManager.CheckPasswordAsync(user, input.OldPassword);
            if (!isOldPasswordCorrect)
            {
                throw new UserFriendlyException(L["OldPasswordIncorrect"]);
            }

            // Check that the new password is different
            if (input.OldPassword == input.NewPassword)
            {
                throw new UserFriendlyException(L["NewPasswordMustBeDifferent"]);
            }

            var changeResult = await _userManager.ChangePasswordAsync(user, input.OldPassword, input.NewPassword);

            if (!changeResult.Succeeded)
            {
                var errors = string.Join("; ", changeResult.Errors.Select(e => e.Description));
                throw new UserFriendlyException(L["ResetPasswordFailed"], errors);
            }

            // Disable "ShouldChangePasswordOnNextLogin" flag
            var prop = typeof(Volo.Abp.Identity.IdentityUser)
                .GetProperty("ShouldChangePasswordOnNextLogin",
                    System.Reflection.BindingFlags.Instance |
                    System.Reflection.BindingFlags.NonPublic |
                    System.Reflection.BindingFlags.Public);

            if (prop != null)
            {
                prop.SetValue(user, false);
                await _userRepository.UpdateAsync(user);
            }
            else
            {
                throw new UserFriendlyException("Cannot access ShouldChangePasswordOnNextLogin property via reflection.");
            }

            await _userRepository.UpdateAsync(user);

            return new TerminalResetPasswordResponseDto { Success = true };
        }
    }
}
