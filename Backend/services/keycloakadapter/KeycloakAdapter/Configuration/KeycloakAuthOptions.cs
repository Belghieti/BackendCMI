using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace KeycloakAdapter.Configuration
{
    /// <summary>
    /// Configuration options for Keycloak authentication
    /// </summary>
    public class KeycloakAuthOptions
    {
        /// <summary>
        /// Enable or disable Keycloak authentication
        /// </summary>
        public bool Enabled { get; set; }

        /// <summary>
        /// Keycloak realm authority URL (e.g., http://localhost:8080/realms/cmibills)
        /// </summary>
        public string Authority { get; set; } = string.Empty;

        /// <summary>
        /// OAuth2 Client ID
        /// </summary>
        public string ClientId { get; set; } = string.Empty;

        /// <summary>
        /// OAuth2 Client Secret (optional, for confidential clients)
        /// </summary>
        public string? ClientSecret { get; set; }

        /// <summary>
        /// Require HTTPS metadata endpoint
        /// </summary>
        public bool RequireHttpsMetadata { get; set; } = true;

        /// <summary>
        /// Validate token audience
        /// </summary>
        public bool ValidateAudience { get; set; } = false;

        /// <summary>
        /// Clock skew tolerance for token validation
        /// </summary>
        public TimeSpan ClockSkew { get; set; } = TimeSpan.FromMinutes(2);

        /// <summary>
        /// Name of the claim containing the username
        /// </summary>
        public string NameClaimType { get; set; } = "preferred_username";

        /// <summary>
        /// Name of the claim containing roles
        /// </summary>
        public string RoleClaimType { get; set; } = "roles";

        /// <summary>
        /// Extract roles from realm_access claim
        /// </summary>
        public bool UseRealmRoles { get; set; } = true;

        /// <summary>
        /// Extract roles from resource_access claim
        /// </summary>
        public bool UseResourceRoles { get; set; } = true;

        /// <summary>
        /// List of specific client names to extract roles from (empty = all clients)
        /// </summary>
        public List<string> ResourceRoleClients { get; set; } = new();
    }
}
