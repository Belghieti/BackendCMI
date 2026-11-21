using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace KeycloakAdapter.Extensions
{
    public static class AuthorizationExtensions
    {
        /// <summary>
        /// Adds Keycloak-compatible authorization policies
        /// </summary>
        public static IServiceCollection AddKeycloakAuthorization(this IServiceCollection services)
        {
            services.AddAuthorization(options =>
            {
                // Default policy requires authenticated user
                options.DefaultPolicy = new AuthorizationPolicyBuilder(JwtBearerDefaults.AuthenticationScheme)
                    .RequireAuthenticatedUser()
                    .Build();

            });

            return services;
        }

        /// <summary>
        /// Helper to create role-based authorization policy
        /// </summary>
        public static AuthorizationPolicyBuilder RequireKeycloakRole(
            this AuthorizationPolicyBuilder builder,
            params string[] roles)
        {
            return builder.RequireRole(roles);
        }

        /// <summary>
        /// Helper to create claim-based authorization policy
        /// </summary>
        public static AuthorizationPolicyBuilder RequireKeycloakClaim(
            this AuthorizationPolicyBuilder builder,
            string claimType,
            params string[] allowedValues)
        {
            return builder.RequireClaim(claimType, allowedValues);
        }
    }
}
