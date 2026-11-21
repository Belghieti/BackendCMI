using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace KeycloakAdapter.Claims
{
    /// <summary>
    /// Common Keycloak claim types
    /// </summary>
    public static class KeycloakClaimTypes
    {
        /// <summary>
        /// Subject identifier (user ID)
        /// </summary>
        public const string Subject = "sub";

        /// <summary>
        /// Preferred username
        /// </summary>
        public const string PreferredUsername = "preferred_username";

        /// <summary>
        /// Email address
        /// </summary>
        public const string Email = "email";

        /// <summary>
        /// Email verified flag
        /// </summary>
        public const string EmailVerified = "email_verified";

        /// <summary>
        /// Given name (first name)
        /// </summary>
        public const string GivenName = "given_name";

        /// <summary>
        /// Family name (last name)
        /// </summary>
        public const string FamilyName = "family_name";

        /// <summary>
        /// Realm access roles
        /// </summary>
        public const string RealmAccess = "realm_access";

        /// <summary>
        /// Resource/client access roles
        /// </summary>
        public const string ResourceAccess = "resource_access";

        /// <summary>
        /// Authorized party (client ID that requested the token)
        /// </summary>
        public const string AuthorizedParty = "azp";

        /// <summary>
        /// Session state
        /// </summary>
        public const string SessionState = "session_state";

        /// <summary>
        /// OAuth2 scopes
        /// </summary>
        public const string Scope = "scope";

        /// <summary>
        /// Tenant identifier (custom claim)
        /// </summary>
        public const string TenantId = "tenant_id";

        /// <summary>
        /// Groups the user belongs to
        /// </summary>
        public const string Groups = "groups";
    }
}
