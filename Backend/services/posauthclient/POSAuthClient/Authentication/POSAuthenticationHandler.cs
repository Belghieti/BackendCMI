using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Threading.Tasks;
using CMIBills.Authentication.POS.Services;
using System.Collections.Generic;
using System.Linq;

namespace CMIBills.Authentication.POS.Authentication
{
    public class POSAuthenticationHandler : AuthenticationHandler<POSAuthenticationOptions>
    {
        private readonly POSSessionValidationService _posSessionValidationService;

        public POSAuthenticationHandler(
            IOptionsMonitor<POSAuthenticationOptions> options,
            ILoggerFactory logger,
            UrlEncoder encoder,
            ISystemClock clock,
            POSSessionValidationService posSessionValidationService)
            : base(options, logger, encoder, clock)
        {
            _posSessionValidationService = posSessionValidationService;
        }

        protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            // Extract terminal ID and session token from headers
            var (terminalId, sessionToken) = ExtractCredentials();
            
            if (string.IsNullOrEmpty(terminalId) || string.IsNullOrEmpty(sessionToken))
            {
                Logger.LogDebug("Missing terminal ID or session token in request");
                return AuthenticateResult.NoResult();
            }

            // Validate session via service
            var validationResult = await _posSessionValidationService.ValidateSessionAsync(terminalId, sessionToken);
            
            if (validationResult == null || !validationResult.Success)
            {
                Logger.LogWarning("Session validation failed for terminal {TerminalId}: {ErrorMessage}", 
                    terminalId, validationResult?.ErrorMessage ?? "Unknown error");
                
                return AuthenticateResult.Fail($"Authentication failed: {validationResult?.ErrorMessage ?? "Unknown error"}");
            }

            // Create claims identity
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, terminalId),
                new Claim(POSClaimTypes.TerminalId, terminalId),
                new Claim(POSClaimTypes.SessionId, validationResult.SessionId ?? string.Empty),
                new Claim(POSClaimTypes.SessionToken, validationResult.SessionToken ?? sessionToken)
            };

            // Surface the terminal/session token's clientType (e.g. "SoftPOS", "ClassicPOS") as a
            // claim on the POS identity. This is what lets a terminal-only request (no Bearer) still
            // carry clientType into the merged principal for the app-layer enforcer. The token was
            // just validated server-side above, so reading its claims here is safe.
            var clientType = ClientTypeClaimReader.ExtractFromToken(validationResult.SessionToken ?? sessionToken);
            if (!string.IsNullOrEmpty(clientType))
            {
                claims.Add(new Claim(POSClaimTypes.ClientType, clientType));
            }

            // Add session expiration if available
            if (validationResult.ExpiresAt.HasValue)
            {
                claims.Add(new Claim(POSClaimTypes.ExpiresAt, validationResult.ExpiresAt.Value.ToString("O")));
            }

            // Add authenticated at if available
            if (validationResult.AuthenticatedAt.HasValue)
            {
                claims.Add(new Claim(POSClaimTypes.AuthenticatedAt, validationResult.AuthenticatedAt.Value.ToString("O")));
            }

            // Add trust level if available
            if (!string.IsNullOrEmpty(validationResult.TrustLevel))
            {
                claims.Add(new Claim(POSClaimTypes.TrustLevel, validationResult.TrustLevel));
            }

            // Add permissions if available
            if (validationResult.Permissions != null)
            {
                foreach (var permission in validationResult.Permissions.Where(p => !string.IsNullOrEmpty(p)))
                {
                    claims.Add(new Claim(POSClaimTypes.Permission, permission));
                }
            }

            // Add session data as claims if available
            if (validationResult.SessionData != null)
            {
                foreach (var sessionData in validationResult.SessionData)
                {
                    if (!string.IsNullOrEmpty(sessionData.Key) && !string.IsNullOrEmpty(sessionData.Value))
                    {
                        claims.Add(new Claim($"session_{sessionData.Key}", sessionData.Value));
                    }
                }
            }

            var identity = new ClaimsIdentity(claims, Scheme.Name);
            var principal = new ClaimsPrincipal(identity);
            var ticket = new AuthenticationTicket(principal, Scheme.Name);

            Logger.LogInformation("Successfully authenticated terminal {TerminalId} with session {SessionId}", 
                terminalId, validationResult.SessionId);

            return AuthenticateResult.Success(ticket);
        }

        private (string terminalId, string sessionToken) ExtractCredentials()
        {
            // Try custom headers (recommended for POS systems)
            var terminalId = Request.Headers["X-Terminal-ID"].FirstOrDefault();
            var sessionToken = Request.Headers["X-Session-Token"].FirstOrDefault();

            if (!string.IsNullOrEmpty(terminalId) && !string.IsNullOrEmpty(sessionToken))
            {
                return (terminalId, sessionToken);
            }

            // Fallback to Authorization header: "Bearer terminal-id:session-token"
            var authHeader = Request.Headers.Authorization.FirstOrDefault();
            if (!string.IsNullOrEmpty(authHeader) && authHeader.StartsWith("Bearer "))
            {
                var credentials = authHeader["Bearer ".Length..].Trim();
                var parts = credentials.Split(':', 2);
                if (parts.Length == 2)
                {
                    return (parts[0], parts[1]);
                }
            }

            return (null, null);
        }
    }

    public class POSAuthenticationOptions : AuthenticationSchemeOptions
    {
        public const string DefaultScheme = "POSAuth";
        public const string DisplayName = "POS Terminal Authentication";
    }
}
