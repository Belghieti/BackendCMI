using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CMIBills.Notification.Authentication;

/// <summary>
/// Options for the internal service API-key authentication scheme.
/// </summary>
public class ServiceApiKeyOptions : AuthenticationSchemeOptions
{
}

/// <summary>
/// Authenticates internal service-to-service calls (e.g. Payment -> /send/text) using a shared
/// secret sent in the <c>X-Internal-Api-Key</c> header. The secret is read from configuration
/// (<c>Notification:InternalApiKey</c> / env <c>Notification__InternalApiKey</c>) and compared in
/// constant time. On success an authenticated principal carrying <c>client_type=service</c> is issued.
/// </summary>
public class ServiceApiKeyHandler : AuthenticationHandler<ServiceApiKeyOptions>
{
    public const string SchemeName = "ServiceApiKey";
    public const string HeaderName = "X-Internal-Api-Key";
    public const string ConfigKey = "Notification:InternalApiKey";

    private readonly IConfiguration _configuration;

    public ServiceApiKeyHandler(
        IOptionsMonitor<ServiceApiKeyOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        IConfiguration configuration)
        : base(options, logger, encoder)
    {
        _configuration = configuration;
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        // No header -> not our concern; let other schemes (JWT) handle the request.
        if (!Request.Headers.TryGetValue(HeaderName, out var providedValues))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var providedKey = providedValues.ToString();
        var configuredKey = _configuration[ConfigKey];

        if (string.IsNullOrEmpty(configuredKey))
        {
            Logger.LogWarning(
                "{Scheme}: no '{ConfigKey}' configured; rejecting service-key request.",
                SchemeName, ConfigKey);
            return Task.FromResult(AuthenticateResult.Fail("Service API key is not configured."));
        }

        if (string.IsNullOrEmpty(providedKey) || !FixedTimeEquals(providedKey, configuredKey))
        {
            return Task.FromResult(AuthenticateResult.Fail("Invalid service API key."));
        }

        var claims = new[]
        {
            new Claim("client_type", "service"),
            new Claim(ClaimTypes.NameIdentifier, "internal-service")
        };

        var identity = new ClaimsIdentity(claims, Scheme.Name);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, Scheme.Name);

        return Task.FromResult(AuthenticateResult.Success(ticket));
    }

    private static bool FixedTimeEquals(string provided, string expected)
    {
        var providedBytes = Encoding.UTF8.GetBytes(provided);
        var expectedBytes = Encoding.UTF8.GetBytes(expected);

        // FixedTimeEquals returns false (without early-out) when lengths differ.
        return CryptographicOperations.FixedTimeEquals(providedBytes, expectedBytes);
    }
}
