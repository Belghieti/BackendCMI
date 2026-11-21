using CMIBills.Authentication.POS.Authentication;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Threading.Tasks;

namespace POSAuthClient.Authentication
{
    /// <summary>
    /// Permissive sibling of <see cref="DualAuthenticationHandler"/> for the data-driven
    /// (PDV x mode) payment endpoints. It uses the SAME primitives as DualAuth - it merges a
    /// Bearer (user) identity and a POSAuth (terminal) identity - but does NOT hard-require either
    /// leg. Any credential that IS presented is fully validated and, if invalid/expired,
    /// authentication FAILS (fail-closed). When nothing is presented it yields no identity and the
    /// app-layer AuthRequirementEnforcer owns the actual user/terminal requirement decision.
    ///
    /// One deliberate refinement vs. DualAuth: the POSAuth <see cref="ClaimTypes.NameIdentifier"/>
    /// (= terminal id) is NOT copied into the merged identity, so a terminal-only request never
    /// exposes a NameIdentifier that the app-layer enforcer could mistake for a user identity. The
    /// terminal is fully represented by the terminal_id / session_* claims.
    /// </summary>
    public class ConditionalAuthenticationHandler : AuthenticationHandler<ConditionalAuthenticationOptions>
    {
        public ConditionalAuthenticationHandler(
            IOptionsMonitor<ConditionalAuthenticationOptions> options,
            ILoggerFactory logger,
            UrlEncoder encoder,
            ISystemClock clock)
            : base(options, logger, encoder, clock)
        {
        }

        protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var authHeader = Request.Headers["Authorization"].FirstOrDefault();
            var bearerToken = authHeader?.Replace("Bearer ", "").Trim();
            var terminalId = Request.Headers["X-Terminal-ID"].FirstOrDefault();
            var sessionToken = Request.Headers["X-Session-Token"].FirstOrDefault();

            var bearerPresented = !string.IsNullOrEmpty(bearerToken);
            var terminalPresented = !string.IsNullOrEmpty(terminalId) && !string.IsNullOrEmpty(sessionToken);

            var claims = new List<Claim>();
            var anyValidated = false;

            // USER (Bearer) leg - validate & merge ONLY if presented; fail-closed if invalid/expired.
            if (bearerPresented)
            {
                var bearerResult = await Context.AuthenticateAsync(JwtBearerDefaults.AuthenticationScheme);
                if (!bearerResult.Succeeded)
                {
                    Logger.LogWarning("ConditionalAuth: Bearer token presented but validation failed - {Failure}", bearerResult.Failure?.Message);
                    return AuthenticateResult.Fail($"Bearer authentication failed: {bearerResult.Failure?.Message ?? "Unknown error"}");
                }

                claims.AddRange(bearerResult.Principal.Claims);

                // Map Bearer 'sub' to 'user_id' to mirror DualAuth and avoid conflict with the POS 'sub'.
                var bearerSub = bearerResult.Principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (!string.IsNullOrEmpty(bearerSub) && claims.All(c => c.Type != "user_id"))
                {
                    claims.Add(new Claim("user_id", bearerSub));
                }

                anyValidated = true;
            }

            // TERMINAL (POSAuth) leg - validate & merge ONLY if presented; fail-closed if invalid/expired.
            if (terminalPresented)
            {
                var posResult = await Context.AuthenticateAsync(POSAuthenticationOptions.DefaultScheme);
                if (!posResult.Succeeded)
                {
                    Logger.LogWarning("ConditionalAuth: Terminal credentials presented but session validation failed - {Failure}", posResult.Failure?.Message);
                    return AuthenticateResult.Fail($"POS authentication failed: {posResult.Failure?.Message ?? "Unknown error"}");
                }

                // Copy POS claims EXCEPT NameIdentifier: the terminal id lives in terminal_id, and we
                // must never let it masquerade as a user identity for the app-layer enforcer.
                foreach (var claim in posResult.Principal.Claims.Where(c => c.Type != ClaimTypes.NameIdentifier))
                {
                    claims.Add(claim);
                }

                anyValidated = true;
            }

            // Nothing presented -> no identity to assert. The app-layer enforcer decides
            // (e.g. a "None" requirement is satisfiable without any credentials).
            if (!anyValidated)
            {
                return AuthenticateResult.NoResult();
            }

            // Collapse clientType to a single, terminal-preferred claim so the app-layer enforcer
            // reads the authoritative value: the terminal/session token wins over the Bearer, and a
            // terminal-only request still carries clientType (surfaced by the POSAuth handler).
            claims.RemoveAll(c => c.Type == ClientTypeClaimReader.ClientTypeClaim
                                  || c.Type == ClientTypeClaimReader.AltClientTypeClaim);
            var resolvedClientType = ClientTypeClaimReader.Resolve(sessionToken, bearerToken);
            if (!string.IsNullOrEmpty(resolvedClientType))
            {
                claims.Add(new Claim(ClientTypeClaimReader.ClientTypeClaim, resolvedClientType));
            }

            var identity = new ClaimsIdentity(claims, Scheme.Name);
            var principal = new ClaimsPrincipal(identity);
            var ticket = new AuthenticationTicket(principal, Scheme.Name);
            return AuthenticateResult.Success(ticket);
        }
    }

    public class ConditionalAuthenticationOptions : AuthenticationSchemeOptions
    {
        public const string DefaultScheme = "ConditionalAuth";
        public const string DisplayName = "Conditional Payment Authentication (optional User + optional Terminal)";
    }
}
