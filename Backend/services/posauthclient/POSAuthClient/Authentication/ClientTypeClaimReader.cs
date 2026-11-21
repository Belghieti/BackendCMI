using System;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;

namespace CMIBills.Authentication.POS.Authentication
{
    /// <summary>
    /// Reads the <c>clientType</c> claim from a JWT (the POS terminal/session token or the user
    /// Bearer token) WITHOUT signature validation. Callers are responsible for having validated the
    /// token first (both handlers do: Bearer via the JwtBearer scheme, terminal via POSAuth).
    ///
    /// Purpose: surface <c>clientType</c> into the merged principal so the app-layer
    /// <c>AuthRequirementEnforcer</c> can read it EVEN on a terminal-only request (no Bearer). The
    /// terminal/session token is the trusted, authoritative source for clientType (it is derived
    /// server-side from the terminal's own type), so <see cref="Resolve"/> prefers it over the Bearer.
    /// </summary>
    public static class ClientTypeClaimReader
    {
        /// <summary>Canonical claim type the enforcer and rules key on.</summary>
        public const string ClientTypeClaim = "clientType";

        /// <summary>Legacy/alternate spelling accepted on the wire.</summary>
        public const string AltClientTypeClaim = "client_type";

        /// <summary>
        /// Extract clientType from a single JWT. Returns <c>null</c> when the token is missing,
        /// unreadable, or carries no clientType claim.
        /// </summary>
        public static string ExtractFromToken(string token)
        {
            if (string.IsNullOrWhiteSpace(token))
            {
                return null;
            }

            try
            {
                var handler = new JwtSecurityTokenHandler();
                if (!handler.CanReadToken(token))
                {
                    return null;
                }

                var jwt = handler.ReadJwtToken(token);
                return jwt.Claims
                    .FirstOrDefault(c => c.Type == ClientTypeClaim || c.Type == AltClientTypeClaim)?
                    .Value;
            }
            catch
            {
                // Never let a malformed token throw during auth; treat as "no clientType".
                return null;
            }
        }

        /// <summary>
        /// Resolve the effective clientType, PREFERRING the terminal/session token and falling back
        /// to the Bearer token. This enforces "the terminal claim wins" so a terminal-only request is
        /// classified correctly and a user token can never downgrade a terminal's real client type.
        /// </summary>
        public static string Resolve(string sessionToken, string bearerToken)
        {
            return ExtractFromToken(sessionToken) ?? ExtractFromToken(bearerToken);
        }
    }
}
