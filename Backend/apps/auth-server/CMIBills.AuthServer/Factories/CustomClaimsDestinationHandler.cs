using Microsoft.Extensions.Logging;
using OpenIddict.Abstractions; // Nécessaire pour SetAccessTokenLifetime
using System;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;
using Volo.Abp.OpenIddict;

namespace CMIBills.AuthServer.Factories
{
    public class CustomClaimsDestinationHandler : IAbpOpenIddictClaimsPrincipalHandler, ITransientDependency
    {
        private readonly ILogger<CustomClaimsDestinationHandler> _logger;

        public CustomClaimsDestinationHandler(ILogger<CustomClaimsDestinationHandler> logger)
        {
            _logger = logger;
        }

        public virtual Task HandleAsync(AbpOpenIddictClaimsPrincipalHandlerContext context)
        {
            foreach (var claim in context.Principal.Claims)
            {
                if (claim.Type == "user_operators" ||
                    claim.Type == "user_pdvs" ||
                    claim.Type == "user_terminals" ||
                    claim.Type == "user_operator_codes" ||
                    claim.Type == "user_pdv_codes" ||
                    claim.Type == "user_terminal_codes" ||
                    claim.Type == "assigned_actor_type" ||
                    claim.Type == "access_token_ttl_minutes" ||
                    claim.Type == "refresh_token_ttl_minutes" ||
                    claim.Type == "clientType")  // ← NEW: Export clientType claim to AccessToken for conditional auth
                {
                    claim.SetDestinations(OpenIddictConstants.Destinations.AccessToken);
                }
            }

            // 2. Gestion des durées de vie (Logique intégrée ici)
            ApplyTokenLifetimes(context);

            return Task.CompletedTask;
        }

        private void ApplyTokenLifetimes(AbpOpenIddictClaimsPrincipalHandlerContext context)
        {
            // Récupération des claims
            var accessClaim = context.Principal.FindFirst("access_token_ttl_minutes");
            var refreshClaim = context.Principal.FindFirst("refresh_token_ttl_minutes");

            if (accessClaim != null && int.TryParse(accessClaim.Value, out int accessMinutes))
            {
                context.Principal.SetAccessTokenLifetime(TimeSpan.FromMinutes(accessMinutes));
                _logger.LogInformation("Custom AccessToken Lifetime set to {Minutes} minutes", accessMinutes);
            }

            if (refreshClaim != null && int.TryParse(refreshClaim.Value, out int refreshMinutes))
            {
                context.Principal.SetRefreshTokenLifetime(TimeSpan.FromMinutes(refreshMinutes));
                _logger.LogInformation("Custom RefreshToken Lifetime set to {Minutes} minutes", refreshMinutes);
            }
        }
    }
}