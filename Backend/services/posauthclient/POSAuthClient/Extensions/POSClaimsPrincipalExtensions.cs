using System;
using System.Security.Claims;
using CMIBills.Authentication.POS.Authentication;

namespace CMIBills.Authentication.POS.Extensions
{
    public static class POSClaimsPrincipalExtensions
    {
        public static string GetTerminalId(this ClaimsPrincipal principal)
        {
            return principal.FindFirst(POSClaimTypes.TerminalId)?.Value;
        }

        public static string GetSessionId(this ClaimsPrincipal principal)
        {
            return principal.FindFirst(POSClaimTypes.SessionId)?.Value;
        }

        public static string GetSessionToken(this ClaimsPrincipal principal)
        {
            return principal.FindFirst(POSClaimTypes.SessionToken)?.Value;
        }

        public static string GetTrustLevel(this ClaimsPrincipal principal)
        {
            return principal.FindFirst(POSClaimTypes.TrustLevel)?.Value;
        }

        public static DateTime? GetExpiresAt(this ClaimsPrincipal principal)
        {
            var claim = principal.FindFirst(POSClaimTypes.ExpiresAt)?.Value;
            return DateTime.TryParse(claim, out var result) ? result : null;
        }

        public static DateTime? GetAuthenticatedAt(this ClaimsPrincipal principal)
        {
            var claim = principal.FindFirst(POSClaimTypes.AuthenticatedAt)?.Value;
            return DateTime.TryParse(claim, out var result) ? result : null;
        }

        public static bool IsSessionExpired(this ClaimsPrincipal principal)
        {
            var expiresAt = principal.GetExpiresAt();
            return expiresAt.HasValue && expiresAt.Value < DateTime.UtcNow;
        }
    }
}
