using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Volo.Abp.Security.Claims;

namespace KeycloakAdapter.Utils
{
    public static class ClaimMapper
    {
        /// <summary>
        /// Maps standard Keycloak claims to ABP claim types
        /// </summary>
        public static void MapStandardClaims(ClaimsIdentity identity)
        {
            MapClaim(identity, "sub", AbpClaimTypes.UserId);
            MapClaim(identity, "preferred_username", AbpClaimTypes.UserName);
            MapClaim(identity, "email", AbpClaimTypes.Email);
            MapClaim(identity, "email_verified", AbpClaimTypes.EmailVerified);
            MapClaim(identity, "given_name", AbpClaimTypes.Name);
            MapClaim(identity, "family_name", AbpClaimTypes.SurName);
            MapClaim(identity, "phone_number", AbpClaimTypes.PhoneNumber);
            MapClaim(identity, "phone_number_verified", AbpClaimTypes.PhoneNumberVerified);
        }

        /// <summary>
        /// Extracts realm roles from the realm_access claim
        /// </summary>
        public static void ExtractRealmRoles(ClaimsIdentity identity)
        {
            var realmAccessClaim = identity.FindFirst("realm_access")?.Value;
            if (string.IsNullOrEmpty(realmAccessClaim))
                return;

            try
            {
                using var doc = JsonDocument.Parse(realmAccessClaim);
                if (!doc.RootElement.TryGetProperty("roles", out var roles))
                    return;

                foreach (var role in roles.EnumerateArray())
                {
                    var roleName = role.GetString();
                    if (roleName != null && !identity.HasClaim(ClaimTypes.Role, roleName))
                    {
                        identity.AddClaim(new Claim(ClaimTypes.Role, roleName));
                    }
                }
            }
            catch (JsonException)
            {
                // Silently ignore malformed realm_access
            }
        }

        /// <summary>
        /// Extracts client/resource roles from the resource_access claim
        /// </summary>
        public static void ExtractResourceRoles(ClaimsIdentity identity, List<string>? allowedClients = null)
        {
            var resourceAccessClaim = identity.FindFirst("resource_access")?.Value;
            if (string.IsNullOrEmpty(resourceAccessClaim))
                return;

            try
            {
                using var doc = JsonDocument.Parse(resourceAccessClaim);
                foreach (var client in doc.RootElement.EnumerateObject())
                {
                    // If allowedClients is specified, only extract from those clients
                    if (allowedClients != null && allowedClients.Count > 0
                        && !allowedClients.Contains(client.Name))
                    {
                        continue;
                    }

                    if (!client.Value.TryGetProperty("roles", out var roles))
                        continue;

                    foreach (var role in roles.EnumerateArray())
                    {
                        var roleName = role.GetString();
                        if (roleName != null && !identity.HasClaim(ClaimTypes.Role, roleName))
                        {
                            identity.AddClaim(new Claim(ClaimTypes.Role, roleName));

                            // Optionally add prefixed role to identify source client
                            var prefixedRole = $"{client.Name}:{roleName}";
                            if (!identity.HasClaim(ClaimTypes.Role, prefixedRole))
                            {
                                identity.AddClaim(new Claim(ClaimTypes.Role, prefixedRole));
                            }
                        }
                    }
                }
            }
            catch (JsonException)
            {
                // Silently ignore malformed resource_access
            }
        }

        /// <summary>
        /// Syncs standard role claims to ABP role claims
        /// </summary>
        public static void SyncRoleClaims(ClaimsIdentity identity)
        {
            foreach (var roleClaim in identity.FindAll(ClaimTypes.Role).ToList())
            {
                if (!identity.HasClaim(AbpClaimTypes.Role, roleClaim.Value))
                {
                    identity.AddClaim(new Claim(AbpClaimTypes.Role, roleClaim.Value));
                }
            }
        }

        /// <summary>
        /// Maps a single claim from one type to another if it doesn't already exist
        /// </summary>
        private static void MapClaim(ClaimsIdentity identity, string fromClaimType, string toClaimType)
        {
            var claim = identity.FindFirst(fromClaimType);
            if (claim != null && identity.FindFirst(toClaimType) == null)
            {
                identity.AddClaim(new Claim(toClaimType, claim.Value));
            }
        }
    }
}
