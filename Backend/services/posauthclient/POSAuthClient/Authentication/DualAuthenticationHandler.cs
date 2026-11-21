using CMIBills.Authentication.POS.Authentication;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Org.BouncyCastle.Asn1.Ocsp;
using POSAuthClient.Models;
using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Text.Encodings.Web;
using System.Threading.Tasks;

namespace POSAuthClient.Authentication
{
    public class DualAuthenticationHandler : AuthenticationHandler<DualAuthenticationOptions>
    {
        private readonly IOptionsMonitor<ConditionalAuthorizationOptions> _authOptionsMonitor;

        public DualAuthenticationHandler(
            IOptionsMonitor<DualAuthenticationOptions> options,
            ILoggerFactory logger,
            UrlEncoder encoder,
            ISystemClock clock,
            IOptionsMonitor<ConditionalAuthorizationOptions> authOptionsMonitor)
            : base(options, logger, encoder, clock)
        {
            _authOptionsMonitor = authOptionsMonitor;
        }

        protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            Logger.LogDebug("DualAuth: Starting authentication");

            // 1. Extract Bearer token
            var authHeader = Request.Headers["Authorization"].FirstOrDefault();
            var bearerToken = authHeader?.Replace("Bearer ", "").Trim();

            // 2. Extract POS credentials
            var terminalId = Request.Headers["X-Terminal-ID"].FirstOrDefault();
            var sessionToken = Request.Headers["X-Session-Token"].FirstOrDefault();

            Logger.LogDebug("DualAuth: Bearer token present: {HasBearer}, POS credentials present: {HasPOS}",
                !string.IsNullOrEmpty(bearerToken),
                !string.IsNullOrEmpty(terminalId) && !string.IsNullOrEmpty(sessionToken));

            // 3. Check if Bearer token is missing
            if (string.IsNullOrEmpty(bearerToken))
            {
                Logger.LogWarning("DualAuth: Bearer token is missing");
                return AuthenticateResult.Fail("Bearer token is required for dual authentication");
            }

            // 4. Resolve clientType to determine auth requirements. Prefer the terminal/session token
            // (authoritative, derived from the terminal's own type) and fall back to the Bearer, so a
            // terminal-only SoftPOS request is classified correctly rather than defaulting to unknown.
            var clientType = ClientTypeClaimReader.Resolve(sessionToken, bearerToken);
            var authOptions = _authOptionsMonitor.CurrentValue;

            // Get applicable rule based on clientType
            var appliedRule = GetApplicableRule(authOptions, clientType);

            Logger.LogDebug("DualAuth: ClientType={ClientType}, AppliedRule={RuleDescription}, RequireTerminalAuth={RequireTerminalAuth}",
                clientType ?? "unknown", appliedRule.Description, appliedRule.RequireTerminalAuth);

            // 5. Check if POS credentials are required by the rule and missing
            if (appliedRule.RequireTerminalAuth && (string.IsNullOrEmpty(terminalId) || string.IsNullOrEmpty(sessionToken)))
            {
                Logger.LogWarning("DualAuth: POS credentials (X-Terminal-ID or X-Session-Token) are missing (required by rule). ClientType={ClientType}", clientType);
                return AuthenticateResult.Fail("POS terminal credentials are required for dual authentication");
            }

            // 6. Validate Bearer token structure and expiration
            var tokenValidation = ValidateBearerToken(bearerToken);
            if (!tokenValidation.IsValid)
            {
                Logger.LogWarning("DualAuth: Bearer token validation failed - {ErrorMessage}", tokenValidation.ErrorMessage);
                return AuthenticateResult.Fail($"Bearer token validation failed: {tokenValidation.ErrorMessage}");
            }

            // 7. Invoke Bearer authentication scheme to validate the JWT properly
            Logger.LogDebug("DualAuth: Invoking Bearer authentication");
            var bearerResult = await Context.AuthenticateAsync("Bearer");
            if (!bearerResult.Succeeded)
            {
                Logger.LogWarning("DualAuth: Bearer authentication failed - {Failure}", bearerResult.Failure?.Message);
                return AuthenticateResult.Fail($"Bearer authentication failed: {bearerResult.Failure?.Message ?? "Unknown error"}");
            }

            // 8. Conditionally invoke POS authentication based on rule
            ClaimsPrincipal principal;
            string terminalLogInfo = terminalId ?? "none";

            if (appliedRule.RequireTerminalAuth)
            {
                Logger.LogDebug("DualAuth: Invoking POS authentication (required by rule)");
                var posResult = await Context.AuthenticateAsync("POSAuth");
                if (!posResult.Succeeded)
                {
                    Logger.LogWarning("DualAuth: POS authentication failed - {Failure}. ClientType={ClientType}", posResult.Failure?.Message, clientType);
                    return AuthenticateResult.Fail($"POS authentication failed: {posResult.Failure?.Message ?? "Unknown error"}");
                }

                // Merge both identities into a single principal
                var combinedClaims = bearerResult.Principal.Claims.ToList();
                combinedClaims.AddRange(posResult.Principal.Claims);

                // Map Bearer 'sub' to 'user_id' to avoid conflict with POS 'sub'
                var bearerSub = bearerResult.Principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (!string.IsNullOrEmpty(bearerSub) && !combinedClaims.Any(c => c.Type == "user_id"))
                {
                    combinedClaims.Add(new Claim("user_id", bearerSub));
                }

                // Normalize clientType to a single, terminal-preferred claim. Both the Bearer and the
                // POS identity may carry one; the enforcer reads the FIRST match, so collapse to the
                // authoritative terminal/session value (fallback Bearer) to avoid ambiguity.
                NormalizeClientType(combinedClaims, sessionToken, bearerToken);

                var identity = new ClaimsIdentity(combinedClaims, Scheme.Name);
                principal = new ClaimsPrincipal(identity);

                Logger.LogInformation("DualAuth: Successfully authenticated with both Bearer and POS credentials. User: {UserId}, Terminal: {TerminalId}, ClientType: {ClientType}",
                    bearerSub, terminalId, clientType);
            }
            else
            {
                // POS authentication not required by rule (e.g., SoftPOS)
                Logger.LogDebug("DualAuth: Skipping POS authentication (not required by rule). ClientType={ClientType}", clientType);

                // For SoftPOS, create a new identity with Bearer claims but using DualAuth scheme
                // This ensures consistent claim handling across both SoftPOS and ClassicPOS paths
                var bearerClaims = bearerResult.Principal.Claims.ToList();
                var bearerSub = bearerResult.Principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (!string.IsNullOrEmpty(bearerSub) && !bearerClaims.Any(c => c.Type == "user_id"))
                {
                    bearerClaims.Add(new Claim("user_id", bearerSub));
                }

                // No terminal leg here, so clientType comes from the Bearer (if any). Still normalize
                // to a single claim for consistency with the terminal-required path.
                NormalizeClientType(bearerClaims, sessionToken, bearerToken);

                var identity = new ClaimsIdentity(bearerClaims, Scheme.Name);
                principal = new ClaimsPrincipal(identity);

                Logger.LogInformation("DualAuth: Successfully authenticated with Bearer token only (POS not required). User: {UserId}, ClientType: {ClientType}",
                    identity.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? identity.FindFirst("user_id")?.Value, clientType);
            }

            var ticket = new AuthenticationTicket(principal, Scheme.Name);
            return AuthenticateResult.Success(ticket);
        }

        /// <summary>
        /// Collapse the clientType claims in <paramref name="claims"/> to a single, terminal-preferred
        /// value. Removes any clientType/client_type claims (whether they came from the Bearer or the
        /// POS identity) and re-adds one authoritative <c>clientType</c> claim resolved from the
        /// terminal/session token first, then the Bearer.
        /// </summary>
        private static void NormalizeClientType(List<Claim> claims, string sessionToken, string bearerToken)
        {
            claims.RemoveAll(c => c.Type == ClientTypeClaimReader.ClientTypeClaim
                                  || c.Type == ClientTypeClaimReader.AltClientTypeClaim);

            var resolved = ClientTypeClaimReader.Resolve(sessionToken, bearerToken);
            if (!string.IsNullOrEmpty(resolved))
            {
                claims.Add(new Claim(ClientTypeClaimReader.ClientTypeClaim, resolved));
            }
        }

        /// <summary>
        /// Get the applicable authorization rule based on clientType.
        /// </summary>
        private ClientTypeRule GetApplicableRule(ConditionalAuthorizationOptions options, string clientType)
        {
            if (!options.Enabled)
            {
                return options.DefaultRule;
            }

            if (!string.IsNullOrEmpty(clientType) && options.Rules.TryGetValue(clientType, out var rule))
            {
                return rule;
            }

            return options.DefaultRule;
        }

        protected override async Task HandleChallengeAsync(AuthenticationProperties properties)
        {
            Response.StatusCode = 401;

            // Check which credential is missing to provide specific error
            var authHeader = Request.Headers["Authorization"].FirstOrDefault();
            var bearerToken = authHeader?.Replace("Bearer ", "").Trim();
            var terminalId = Request.Headers["X-Terminal-ID"].FirstOrDefault();
            var sessionToken = Request.Headers["X-Session-Token"].FirstOrDefault();
            var clientType = ClientTypeClaimReader.Resolve(sessionToken, bearerToken) ?? "unknown";

            if (string.IsNullOrEmpty(bearerToken))
            {
                Response.Headers.Append("WWW-Authenticate", "Bearer error=\"invalid_token\", error_description=\"Bearer token is required\"");
            }
            else
            {
                var authOptions = _authOptionsMonitor.CurrentValue;
                var appliedRule = GetApplicableRule(authOptions, clientType);

                if (appliedRule.RequireTerminalAuth && (string.IsNullOrEmpty(terminalId) || string.IsNullOrEmpty(sessionToken)))
                {
                    Response.Headers.Append("WWW-Authenticate", "POS error=\"invalid_credentials\", error_description=\"X-Terminal-ID and X-Session-Token headers are required (ClientType: " + clientType + ")\"");
                }
                else if (appliedRule.RequireTerminalAuth)
                {
                    // Both credentials present but validation failed
                    Response.Headers.Append("WWW-Authenticate", "Bearer error=\"invalid_token\", error_description=\"Bearer authentication failed\"");
                    Response.Headers.Append("WWW-Authenticate", "POS error=\"invalid_token\", error_description=\"POS authentication failed\"");
                }
                else
                {
                    // POS not required - only Bearer validation failed
                    Response.Headers.Append("WWW-Authenticate", "Bearer error=\"invalid_token\", error_description=\"Bearer authentication failed (ClientType: " + clientType + ")\"");
                }
            }

            await Task.CompletedTask;
        }

        private (bool IsValid, string ErrorMessage) ValidateBearerToken(string token)
        {
            try
            {
                var handler = new JwtSecurityTokenHandler();
                if (!handler.CanReadToken(token))
                {
                    return (false, "Invalid token format");
                }

                var jwtToken = handler.ReadJwtToken(token);

                // Check expiration
                var expClaim = jwtToken.Claims.FirstOrDefault(c => c.Type == "exp")?.Value;
                if (!string.IsNullOrEmpty(expClaim) && long.TryParse(expClaim, out var expUnix))
                {
                    var expiresAt = DateTimeOffset.FromUnixTimeSeconds(expUnix).UtcDateTime;
                    if (expiresAt <= DateTime.UtcNow)
                    {
                        return (false, "Token has expired");
                    }
                }

                // Check not before
                var nbfClaim = jwtToken.Claims.FirstOrDefault(c => c.Type == "nbf")?.Value;
                if (!string.IsNullOrEmpty(nbfClaim) && long.TryParse(nbfClaim, out var nbfUnix))
                {
                    var notBefore = DateTimeOffset.FromUnixTimeSeconds(nbfUnix).UtcDateTime;
                    if (notBefore > DateTime.UtcNow)
                    {
                        return (false, "Token not yet valid");
                    }
                }

                return (true, null);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Error validating bearer token");
                return (false, "Token validation error");
            }
        }
    }

    public class DualAuthenticationOptions : AuthenticationSchemeOptions
    {
        public const string DefaultScheme = "DualAuth";
        public const string DisplayName = "Dual Authentication (User + POS)";
    }
}
