using Microsoft.AspNetCore.Authorization;
using System;

namespace POSAuthClient.Authorization
{
    /// <summary>
    /// Specifies that the class or method requires dual authentication (POS + Bearer).
    /// Works exactly like [Authorize] - supports policy, roles, and authentication schemes.
    /// </summary>
    /// <example>
    /// [RequireDualAuth] - Simple dual auth (existing behavior)
    /// [RequireDualAuth("Permission.Name")] - Dual auth + permission
    /// [RequireDualAuth(Roles = "Admin")] - Dual auth + roles
    /// </example>
    public class RequireDualAuthAttribute : AuthorizeAttribute
    {
        /// <summary>
        /// Initializes a new instance of RequireDualAuthAttribute with default DualAuth policy.
        /// </summary>
        public RequireDualAuthAttribute() : base()
        {
            Policy = "DualAuth";
        }

        /// <summary>
        /// Initializes a new instance of RequireDualAuthAttribute with the specified policy/permission.
        /// </summary>
        /// <param name="policy">The policy or permission name to require for authorization.</param>
        public RequireDualAuthAttribute(string policy) : base(policy)
        {
            if (!string.IsNullOrEmpty(policy))
            {
                // Combine DualAuth with the specified permission
                Policy = $"DualAuth_{policy}";
            }
            else
            {
                Policy = "DualAuth";
            }
        }
    }
}
