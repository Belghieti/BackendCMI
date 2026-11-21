using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Security.Claims;

namespace KeycloakAdapter.CurrentUser
{
    /// <summary>
    /// Contributes additional claims from Keycloak tokens to ABP's ClaimsPrincipal
    /// </summary>
    public class KeycloakClaimsPrincipalContributor : IAbpClaimsPrincipalContributor, ITransientDependency
    {
        public Task ContributeAsync(AbpClaimsPrincipalContributorContext context)
        {
            var identity = context.ClaimsPrincipal.Identities.FirstOrDefault();
            if (identity == null)
                return Task.CompletedTask;

            // Add tenant claim if present in Keycloak token
            var tenantClaim = identity.FindFirst("tenant_id") ?? identity.FindFirst("tenant");
            if (tenantClaim != null && !identity.HasClaim(AbpClaimTypes.TenantId, tenantClaim.Value))
            {
                identity.AddClaim(new Claim(AbpClaimTypes.TenantId, tenantClaim.Value));
            }

            // Add client_id as an additional claim
            var clientIdClaim = identity.FindFirst("azp") ?? identity.FindFirst("client_id");
            if (clientIdClaim != null && !identity.HasClaim("client_id", clientIdClaim.Value))
            {
                identity.AddClaim(new Claim("client_id", clientIdClaim.Value));
            }

            // Add session state for tracking
            var sessionStateClaim = identity.FindFirst("session_state");
            if (sessionStateClaim != null && !identity.HasClaim("session_state", sessionStateClaim.Value))
            {
                identity.AddClaim(new Claim("session_state", sessionStateClaim.Value));
            }

            return Task.CompletedTask;
        }
    }
}
