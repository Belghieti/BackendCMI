using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace KeycloakAdapter.Configuration
{
    /// <summary>
    /// Configuration options for Swagger OAuth2 integration with Keycloak
    /// </summary>
    public class KeycloakSwaggerOptions
    {
        /// <summary>
        /// OAuth2 scopes to request
        /// </summary>
        public List<string> Scopes { get; set; } = new()
        {
            "openid",
            "profile",
            "email"
        };

        /// <summary>
        /// Use PKCE (Proof Key for Code Exchange) - recommended for security
        /// </summary>
        public bool UsePkce { get; set; } = true;

        /// <summary>
        /// API title for Swagger documentation
        /// </summary>
        public string ApiTitle { get; set; } = "API";

        /// <summary>
        /// API version for Swagger documentation
        /// </summary>
        public string ApiVersion { get; set; } = "v1";
    }
}
