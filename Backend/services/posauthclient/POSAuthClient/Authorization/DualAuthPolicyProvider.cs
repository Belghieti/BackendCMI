using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using POSAuthClient.Authentication;
using System;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.Authorization;
using Volo.Abp.Authorization.Permissions;

namespace POSAuthClient.Authorization
{
    /// <summary>
    /// Custom authorization policy provider that handles DualAuth_* policies dynamically.
    /// Enables combining dual authentication with any permission without manual registration.
    /// Also handles ABP permission-based policies that the default provider doesn't know about.
    /// </summary>
    public class DualAuthPolicyProvider : IAuthorizationPolicyProvider
    {
        private readonly IAuthorizationPolicyProvider _defaultPolicyProvider;
        private readonly IPermissionDefinitionManager _permissionDefinitionManager;

        public DualAuthPolicyProvider(
            IOptions<AuthorizationOptions> authorizationOptions,
            IPermissionDefinitionManager permissionDefinitionManager)
        {
            _defaultPolicyProvider = new DefaultAuthorizationPolicyProvider(authorizationOptions);
            _permissionDefinitionManager = permissionDefinitionManager;
        }

        public Task<AuthorizationPolicy?> GetDefaultPolicyAsync()
        {
            return _defaultPolicyProvider.GetDefaultPolicyAsync();
        }

        public Task<AuthorizationPolicy?> GetFallbackPolicyAsync()
        {
            return _defaultPolicyProvider.GetFallbackPolicyAsync();
        }

        public async Task<AuthorizationPolicy?> GetPolicyAsync(string policyName)
        {
            // Check if this is a ConditionalPaymentAuth policy (permissive, data-driven payment auth).
            // Same dynamic-name pattern as DualAuth_*, but the requirement does NOT require a user and
            // enforces the permission only when a user is authenticated (handled in ConditionalPaymentAuthHandler).
            if (!string.IsNullOrEmpty(policyName) &&
                policyName.StartsWith("ConditionalPaymentAuth", StringComparison.OrdinalIgnoreCase))
            {
                // Extract the optional permission after "ConditionalPaymentAuth_" (may be null).
                string? conditionalPermission = null;
                const string conditionalPrefix = "ConditionalPaymentAuth_";
                if (policyName.StartsWith(conditionalPrefix, StringComparison.OrdinalIgnoreCase))
                {
                    conditionalPermission = policyName.Substring(conditionalPrefix.Length);
                }

                var conditionalBuilder = new AuthorizationPolicyBuilder();

                // Single scheme that merges Bearer (user) + POSAuth (terminal) permissively and
                // validates whatever credentials are presented (fail-closed on invalid/expired).
                conditionalBuilder.AddAuthenticationSchemes(ConditionalAuthenticationOptions.DefaultScheme);

                // Permissive requirement: NO RequireAuthenticatedUser and NO unconditional
                // PermissionRequirement - the permission is enforced only when a user is present.
                conditionalBuilder.AddRequirements(new ConditionalPaymentAuthRequirement(conditionalPermission));

                return conditionalBuilder.Build();
            }

            // Check if this is a DualAuth combined policy
            if (!string.IsNullOrEmpty(policyName) && policyName.StartsWith("DualAuth_", StringComparison.OrdinalIgnoreCase))
            {
                // Extract the permission/policy name after "DualAuth_"
                var permissionName = policyName.Substring("DualAuth_".Length);

                // Build the combined policy dynamically
                var policyBuilder = new AuthorizationPolicyBuilder();

                // Use the DualAuth authentication scheme (validates both Bearer + POS)
                policyBuilder.AddAuthenticationSchemes(DualAuthenticationOptions.DefaultScheme);

                // Add DualAuth requirement
                policyBuilder.AddRequirements(new DualAuthRequirement(permissionName));

                // Add permission requirement - ABP's PermissionRequirement handles permission checking
                policyBuilder.AddRequirements(new PermissionRequirement(permissionName));

                return policyBuilder.Build();
            }

            // For non-DualAuth policies, first check if it's a statically registered policy
            var policy = await _defaultPolicyProvider.GetPolicyAsync(policyName);
            if (policy != null)
            {
                return policy;
            }

            // Then check if it's an ABP permission-based policy
            // ABP dynamically creates authorization policies from permission definitions
            var permissions = await _permissionDefinitionManager.GetPermissionsAsync();
            if (permissions.Any(p => p.Name == policyName))
            {
                return new AuthorizationPolicyBuilder()
                    .AddRequirements(new PermissionRequirement(policyName))
                    .Build();
            }

            return null;
        }
    }
}
