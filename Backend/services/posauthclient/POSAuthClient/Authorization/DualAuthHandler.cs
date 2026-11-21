using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using POSAuthClient.Models;
using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace POSAuthClient.Authorization
{
    /// <summary>
    /// Authorization requirement for Dual Authentication.
    /// Marker requirement used by DualAuthHandler.
    /// Supports optional permission for combined authorization.
    /// </summary>
    public class DualAuthRequirement : IAuthorizationRequirement
    {
        /// <summary>
        /// Optional permission to require in addition to dual authentication.
        /// </summary>
        public string Permission { get; }

        public DualAuthRequirement()
        {
        }

        public DualAuthRequirement(string permission)
        {
            Permission = permission;
        }
    }

    //public class DualAuthHandler : AuthorizationHandler<DualAuthRequirement>
    //{
    //    private readonly IHttpContextAccessor _httpContextAccessor;
    //    private readonly ILogger<DualAuthHandler> _logger;

    //    public DualAuthHandler(
    //        IHttpContextAccessor httpContextAccessor,
    //        ILogger<DualAuthHandler> logger)
    //    {
    //        _httpContextAccessor = httpContextAccessor;
    //        _logger = logger;
    //    }

    //    protected override Task HandleRequirementAsync(
    //        AuthorizationHandlerContext context,
    //        DualAuthRequirement requirement)
    //    {
    //        var httpContext = _httpContextAccessor.HttpContext;
    //        if (httpContext == null)
    //        {
    //            _logger.LogWarning("DualAuth: HttpContext is null");
    //            context.Fail();
    //            return Task.CompletedTask;
    //        }

    //        // 1. Extract credentials from request
    //        var authHeader = httpContext.Request.Headers["Authorization"].FirstOrDefault();
    //        var userToken = authHeader?.Replace("Bearer ", "").Trim();
    //        var terminalId = httpContext.Request.Headers["X-Terminal-ID"].FirstOrDefault();
    //        var sessionToken = httpContext.Request.Headers["X-Session-Token"].FirstOrDefault();

    //        // 2. Validate both tokens are present
    //        if (string.IsNullOrEmpty(userToken))
    //        {
    //            _logger.LogWarning("DualAuth: User Bearer token is missing");
    //            httpContext.Response.StatusCode = 401;
    //            httpContext.Response.Headers.Add("WWW-Authenticate", "Bearer error=\"invalid_token\", error_description=\"User token is required\"");
    //            context.Fail();
    //            return Task.CompletedTask;
    //        }

    //        if (string.IsNullOrEmpty(terminalId) || string.IsNullOrEmpty(sessionToken))
    //        {
    //            _logger.LogWarning("DualAuth: POS credentials (X-Terminal-ID or X-Session-Token) are missing");
    //            httpContext.Response.StatusCode = 401;
    //            httpContext.Response.Headers.Add("WWW-Authenticate", "POS error=\"invalid_credentials\", error_description=\"Terminal credentials are required\"");
    //            context.Fail();
    //            return Task.CompletedTask;
    //        }

    //        // 3. Verify POS authentication succeeded (POSAuthenticationHandler already ran)
    //        var posIdentity = context.User.Identities.FirstOrDefault(i => i.AuthenticationType == "POSAuth");
    //        if (posIdentity == null || !posIdentity.IsAuthenticated)
    //        {
    //            _logger.LogWarning("DualAuth: POS authentication failed or not present");
    //            httpContext.Response.StatusCode = 401;
    //            context.Fail();
    //            return Task.CompletedTask;
    //        }

    //        // 4. Validate User Token structure and expiration
    //        var userTokenValidation = ValidateUserToken(userToken);
    //        if (!userTokenValidation.IsValid)
    //        {
    //            _logger.LogWarning("DualAuth: User token validation failed - {Reason}", userTokenValidation.ErrorMessage);
    //            httpContext.Response.StatusCode = 401;
    //            httpContext.Response.Headers.Add("WWW-Authenticate", $"Bearer error=\"invalid_token\", error_description=\"{userTokenValidation.ErrorMessage}\"");
    //            context.Fail();
    //            return Task.CompletedTask;
    //        }

    //        // 5. Validate POS Token expiration
    //        var posExpiresAtClaim = posIdentity.FindFirst("expires_at")?.Value;
    //        if (!string.IsNullOrEmpty(posExpiresAtClaim) && DateTime.TryParse(posExpiresAtClaim, out var posExpiresAt))
    //        {
    //            if (posExpiresAt <= DateTime.UtcNow)
    //            {
    //                _logger.LogWarning("DualAuth: POS session has expired at {ExpiresAt}", posExpiresAt);
    //                httpContext.Response.StatusCode = 401;
    //                httpContext.Response.Headers.Add("WWW-Authenticate", "POS error=\"session_expired\", error_description=\"Terminal session has expired\"");
    //                context.Fail();
    //                return Task.CompletedTask;
    //            }
    //        }

    //        // 6. Merge User Token claims into the existing POS identity
    //        var success = MergeUserTokenClaims(posIdentity, userToken);
    //        if (!success)
    //        {
    //            _logger.LogWarning("DualAuth: Failed to merge User Token claims");
    //            context.Fail();
    //            return Task.CompletedTask;
    //        }

    //        // 7. Add expiration metadata to help with monitoring
    //        var userExpClaim = userTokenValidation.JwtToken.Claims.FirstOrDefault(c => c.Type == "exp")?.Value;
    //        if (!string.IsNullOrEmpty(userExpClaim) && long.TryParse(userExpClaim, out var userExpUnix))
    //        {
    //            var userExpiresAt = DateTimeOffset.FromUnixTimeSeconds(userExpUnix).UtcDateTime;
    //            posIdentity.AddClaim(new Claim("user_token_expires_at", userExpiresAt.ToString("O")));
    //            _logger.LogDebug("DualAuth: User token expires at {ExpiresAt}", userExpiresAt);
    //        }

    //        _logger.LogInformation("DualAuth: Successfully validated and merged both authentication contexts. User: {UserId}, Terminal: {TerminalId}",
    //            posIdentity.FindFirst("user_id")?.Value,
    //            posIdentity.FindFirst("terminal_id")?.Value);

    //        context.Succeed(requirement);
    //        return Task.CompletedTask;
    //    }

    //    private (bool IsValid, string ErrorMessage, JwtSecurityToken JwtToken) ValidateUserToken(string token)
    //    {
    //        try
    //        {
    //            var handler = new JwtSecurityTokenHandler();
    //            if (!handler.CanReadToken(token))
    //            {
    //                return (false, "Invalid token format", null);
    //            }

    //            var jwtToken = handler.ReadJwtToken(token);

    //            // Check expiration
    //            var expClaim = jwtToken.Claims.FirstOrDefault(c => c.Type == "exp")?.Value;
    //            if (!string.IsNullOrEmpty(expClaim) && long.TryParse(expClaim, out var expUnix))
    //            {
    //                var expiresAt = DateTimeOffset.FromUnixTimeSeconds(expUnix).UtcDateTime;
    //                if (expiresAt <= DateTime.UtcNow)
    //                {
    //                    return (false, "User token has expired", jwtToken);
    //                }
    //            }

    //            // Check not before
    //            var nbfClaim = jwtToken.Claims.FirstOrDefault(c => c.Type == "nbf")?.Value;
    //            if (!string.IsNullOrEmpty(nbfClaim) && long.TryParse(nbfClaim, out var nbfUnix))
    //            {
    //                var notBefore = DateTimeOffset.FromUnixTimeSeconds(nbfUnix).UtcDateTime;
    //                if (notBefore > DateTime.UtcNow)
    //                {
    //                    return (false, "User token not yet valid", jwtToken);
    //                }
    //            }

    //            return (true, null, jwtToken);
    //        }
    //        catch (Exception ex)
    //        {
    //            _logger.LogError(ex, "DualAuth: Error validating user token");
    //            return (false, "Token validation error", null);
    //        }
    //    }

    //    private bool MergeUserTokenClaims(ClaimsIdentity identity, string token)
    //    {
    //        if (identity == null) return false;

    //        try
    //        {
    //            var handler = new JwtSecurityTokenHandler();
    //            if (!handler.CanReadToken(token)) return false;

    //            var jwtToken = handler.ReadJwtToken(token);

    //            foreach (var claim in jwtToken.Claims)
    //            {
    //                // Map 'sub' to 'user_id' to avoid conflict with POS terminal 'sub'
    //                if (claim.Type == "sub" || claim.Type == ClaimTypes.NameIdentifier)
    //                {
    //                    if (!identity.HasClaim(c => c.Type == "user_id"))
    //                    {
    //                        identity.AddClaim(new Claim("user_id", claim.Value));
    //                    }
    //                    continue;
    //                }

    //                // Skip standard JWT claims that might conflict or aren't needed
    //                if (claim.Type == "aud" ||
    //                    claim.Type == "iss" ||
    //                    claim.Type == "exp" ||
    //                    claim.Type == "nbf" ||
    //                    claim.Type == "iat" ||
    //                    claim.Type == "jti" ||
    //                    claim.Type == "scope" ||
    //                    claim.Type == "amr")
    //                {
    //                    continue;
    //                }

    //                // Add all other claims if not already present
    //                if (!identity.HasClaim(c => c.Type == claim.Type && c.Value == claim.Value))
    //                {
    //                    identity.AddClaim(new Claim(claim.Type, claim.Value));
    //                }
    //            }

    //            return true;
    //        }
    //        catch (Exception ex)
    //        {
    //            _logger.LogError(ex, "DualAuth: Error merging user claims from token");
    //            return false;
    //        }
    //    }
    //}

    public class DualAuthHandler : AuthorizationHandler<DualAuthRequirement>
    {
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly ILogger<DualAuthHandler> _logger;
        private readonly IOptionsMonitor<ConditionalAuthorizationOptions> _authOptionsMonitor;

        public DualAuthHandler(
            IHttpContextAccessor httpContextAccessor,
            ILogger<DualAuthHandler> logger,
            IOptionsMonitor<ConditionalAuthorizationOptions> authOptionsMonitor)
        {
            _httpContextAccessor = httpContextAccessor;
            _logger = logger;
            _authOptionsMonitor = authOptionsMonitor;
        }

        protected override Task HandleRequirementAsync(
            AuthorizationHandlerContext context,
            DualAuthRequirement requirement)
        {
            var httpContext = _httpContextAccessor.HttpContext;
            if (httpContext == null)
            {
                _logger.LogWarning("DualAuth: HttpContext is null");
                context.Fail();
                return Task.CompletedTask;
            }

            // Get conditional authorization options
            var authOptions = _authOptionsMonitor.CurrentValue;

            // Extract credentials from request
            var authHeader = httpContext.Request.Headers["Authorization"].FirstOrDefault();
            var userToken = authHeader?.Replace("Bearer ", "").Trim();
            var terminalId = httpContext.Request.Headers["X-Terminal-ID"].FirstOrDefault();
            var sessionToken = httpContext.Request.Headers["X-Session-Token"].FirstOrDefault();

            // Check if DualAuth succeeded
            // After DualAuthenticationHandler runs, "DualAuth" identity exists with merged claims from both Bearer and POS
            var dualAuthIdentity = context.User.Identities.FirstOrDefault(i => i.AuthenticationType == "DualAuth");

            if (dualAuthIdentity == null || !dualAuthIdentity.IsAuthenticated)
            {
                _logger.LogWarning("DualAuth: Dual authentication not present or failed");
                context.Fail();
                return Task.CompletedTask;
            }

            // --- CONDITIONAL AUTHORIZATION LOGIC ---
            var decision = EvaluateConditionalAuth(dualAuthIdentity, authOptions, terminalId, sessionToken);

            if (!decision.IsAuthorized)
            {
                LogAuthorizationDecision(decision, isAuthorized: false);
                context.Fail();
                return Task.CompletedTask;
            }

            // If conditional auth passed, continue with existing validation logic for present credentials

            // Validate POS Token expiration from claims (already in merged dualAuthIdentity)
            if (decision.TerminalAuthSatisfied) // Only check if terminal auth was required and satisfied
            {
                var posExpiresAtClaim = dualAuthIdentity.FindFirst("expires_at")?.Value;
                if (!string.IsNullOrEmpty(posExpiresAtClaim) && DateTime.TryParse(posExpiresAtClaim, out var posExpiresAt))
                {
                    if (posExpiresAt <= DateTime.UtcNow)
                    {
                        _logger.LogWarning("DualAuth: POS session has expired at {ExpiresAt}. ClientType={ClientType}", posExpiresAt, decision.ClientType);
                        decision.DenyReason = "POS session expired";
                        LogAuthorizationDecision(decision, isAuthorized: false);
                        context.Fail();
                        return Task.CompletedTask;
                    }
                }
            }

            // Merge User Token claims into the DualAuth identity (if user auth was satisfied)
            if (decision.UserAuthSatisfied && !string.IsNullOrEmpty(userToken))
            {
                var success = MergeUserTokenClaims(dualAuthIdentity, userToken);
                if (!success)
                {
                    _logger.LogWarning("DualAuth: Failed to merge User Token claims. ClientType={ClientType}", decision.ClientType);
                    decision.DenyReason = "Failed to merge user token claims";
                    LogAuthorizationDecision(decision, isAuthorized: false);
                    context.Fail();
                    return Task.CompletedTask;
                }

                // Add expiration metadata
                var userTokenValidation = ValidateUserToken(userToken);
                if (userTokenValidation.IsValid && userTokenValidation.JwtToken != null)
                {
                    var userExpClaim = userTokenValidation.JwtToken.Claims.FirstOrDefault(c => c.Type == "exp")?.Value;
                    if (!string.IsNullOrEmpty(userExpClaim) && long.TryParse(userExpClaim, out var userExpUnix))
                    {
                        var userExpiresAt = DateTimeOffset.FromUnixTimeSeconds(userExpUnix).UtcDateTime;
                        dualAuthIdentity.AddClaim(new Claim("user_token_expires_at", userExpiresAt.ToString("O")));
                        _logger.LogDebug("DualAuth: User token expires at {ExpiresAt}", userExpiresAt);
                    }
                }
            }

            LogAuthorizationDecision(decision, isAuthorized: true);

            _logger.LogInformation("DualAuth: Successfully validated authentication. User: {UserId}, Terminal: {TerminalId}, ClientType: {ClientType}",
                dualAuthIdentity.FindFirst("user_id")?.Value,
                dualAuthIdentity.FindFirst("terminal_id")?.Value,
                decision.ClientType ?? "unknown");

            context.Succeed(requirement);
            return Task.CompletedTask;
        }

        /// <summary>
        /// Evaluates conditional authorization based on clientType claim and configured rules.
        /// </summary>
        private AuthorizationDecision EvaluateConditionalAuth(
            ClaimsIdentity identity,
            ConditionalAuthorizationOptions options,
            string terminalId,
            string sessionToken)
        {
            var decision = new AuthorizationDecision();

            // Extract clientType claim from JWT
            decision.ClientType = identity.FindFirst("clientType")?.Value ??
                                  identity.FindFirst("client_type")?.Value;

            // Get applicable rule
            if (!options.Enabled)
            {
                // Conditional auth disabled: use default rule (require both)
                decision.AppliedRule = options.DefaultRule;
            }
            else if (!string.IsNullOrEmpty(decision.ClientType) && options.Rules.TryGetValue(decision.ClientType, out var rule))
            {
                // Found specific rule for this clientType
                decision.AppliedRule = rule;
            }
            else
            {
                // No specific rule or no clientType claim: use default
                decision.AppliedRule = options.DefaultRule;
            }

            // Evaluate if required auth types are satisfied
            // User auth is satisfied if: not required OR Bearer token present
            decision.UserAuthSatisfied = !decision.AppliedRule.RequireUserAuth ||
                                        (identity.FindFirst(ClaimTypes.NameIdentifier) != null ||
                                         identity.FindFirst("user_id") != null);

            // Terminal auth is satisfied if: not required OR Terminal headers present
            decision.TerminalAuthSatisfied = !decision.AppliedRule.RequireTerminalAuth ||
                                            (!string.IsNullOrEmpty(terminalId) && !string.IsNullOrEmpty(sessionToken));

            // Set deny reason if not authorized
            if (!decision.IsAuthorized)
            {
                var missing = new List<string>();
                if (decision.AppliedRule.RequireUserAuth && !decision.UserAuthSatisfied)
                    missing.Add("user_auth");
                if (decision.AppliedRule.RequireTerminalAuth && !decision.TerminalAuthSatisfied)
                    missing.Add("terminal_auth");

                decision.DenyReason = $"Missing required credentials: {string.Join(", ", missing)}";
            }

            return decision;
        }

        /// <summary>
        /// Log authorization decision if audit logging is enabled.
        /// </summary>
        private void LogAuthorizationDecision(AuthorizationDecision decision, bool isAuthorized)
        {
            if (!_authOptionsMonitor.CurrentValue.AuditLoggingEnabled)
                return;

            var rule = decision.AppliedRule;
            if (isAuthorized)
            {
                _logger.LogInformation(
                    "DualAuth: AUTHORIZED. ClientType={ClientType}, Rule={RuleDescription}, UserAuth={UserAuthRequired}/{UserAuthSatisfied}, TerminalAuth={TerminalAuthRequired}/{TerminalAuthSatisfied}",
                    decision.ClientType ?? "unknown",
                    rule.Description,
                    rule.RequireUserAuth, decision.UserAuthSatisfied,
                    rule.RequireTerminalAuth, decision.TerminalAuthSatisfied);
            }
            else
            {
                _logger.LogWarning(
                    "DualAuth: DENIED. ClientType={ClientType}, Rule={RuleDescription}, Reason={Reason}, UserAuth={UserAuthRequired}/{UserAuthSatisfied}, TerminalAuth={TerminalAuthRequired}/{TerminalAuthSatisfied}",
                    decision.ClientType ?? "unknown",
                    rule.Description,
                    decision.DenyReason,
                    rule.RequireUserAuth, decision.UserAuthSatisfied,
                    rule.RequireTerminalAuth, decision.TerminalAuthSatisfied);
            }
        }

        private (bool IsValid, string ErrorMessage, JwtSecurityToken JwtToken) ValidateUserToken(string token)
        {
            try
            {
                var handler = new JwtSecurityTokenHandler();
                if (!handler.CanReadToken(token))
                {
                    return (false, "Invalid token format", null);
                }

                var jwtToken = handler.ReadJwtToken(token);

                // Check expiration
                var expClaim = jwtToken.Claims.FirstOrDefault(c => c.Type == "exp")?.Value;
                if (!string.IsNullOrEmpty(expClaim) && long.TryParse(expClaim, out var expUnix))
                {
                    var expiresAt = DateTimeOffset.FromUnixTimeSeconds(expUnix).UtcDateTime;
                    if (expiresAt <= DateTime.UtcNow)
                    {
                        return (false, "User token has expired", jwtToken);
                    }
                }

                return (true, null, jwtToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "DualAuth: Error validating user token");
                return (false, "Token validation error", null);
            }
        }

        private bool MergeUserTokenClaims(ClaimsIdentity identity, string token)
        {
            if (identity == null) return false;

            try
            {
                var handler = new JwtSecurityTokenHandler();
                if (!handler.CanReadToken(token)) return false;

                var jwtToken = handler.ReadJwtToken(token);

                foreach (var claim in jwtToken.Claims)
                {
                    // Map 'sub' to 'user_id' to avoid conflict with POS terminal 'sub'
                    if (claim.Type == "sub" || claim.Type == ClaimTypes.NameIdentifier)
                    {
                        if (!identity.HasClaim(c => c.Type == "user_id"))
                        {
                            identity.AddClaim(new Claim("user_id", claim.Value));
                        }
                        continue;
                    }

                    // Skip standard JWT claims that might conflict
                    if (claim.Type == "aud" ||
                        claim.Type == "iss" ||
                        claim.Type == "exp" ||
                        claim.Type == "nbf" ||
                        claim.Type == "iat" ||
                        claim.Type == "jti" ||
                        claim.Type == "scope" ||
                        claim.Type == "amr")
                    {
                        continue;
                    }

                    // Add all other claims if not already present
                    if (!identity.HasClaim(c => c.Type == claim.Type && c.Value == claim.Value))
                    {
                        identity.AddClaim(new Claim(claim.Type, claim.Value));
                    }
                }

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "DualAuth: Error merging user claims from token");
                return false;
            }
        }
    }
}