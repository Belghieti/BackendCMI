

using System.Security.Claims;
using System.Text.Json;
using System.Threading.Tasks;
using KeycloakAdapter.Configuration;
using KeycloakAdapter.Utils;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using Volo.Abp.Security.Claims;

namespace KeycloakAdapter.Extensions
{
    public static class AuthenticationExtensions
    {
        /// <summary>
        /// Adds Keycloak JWT Bearer authentication to the service collection
        /// </summary>
        public static IServiceCollection AddKeycloakAuthentication(
            this IServiceCollection services,
            KeycloakAuthOptions options)
        {
            services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(JwtBearerDefaults.AuthenticationScheme, jwtOptions =>
                {
                    jwtOptions.Authority = options.Authority;
                    jwtOptions.RequireHttpsMetadata = options.RequireHttpsMetadata;
                    jwtOptions.Audience = options.ClientId;

                    jwtOptions.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidIssuer = options.Authority,
                        ValidateAudience = options.ValidateAudience,
                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true,
                        ClockSkew = options.ClockSkew,
                        NameClaimType = options.NameClaimType,
                        RoleClaimType = ClaimTypes.Role
                    };

                    jwtOptions.Events = new JwtBearerEvents
                    {
                        OnTokenValidated = ctx => HandleTokenValidated(ctx, options),
                        OnAuthenticationFailed = ctx => HandleAuthenticationFailed(ctx)
                    };
                });

            return services;
        }

        private static Task HandleTokenValidated(TokenValidatedContext ctx, KeycloakAuthOptions options)
        {
            var identity = ctx.Principal?.Identity as ClaimsIdentity;
            if (identity == null)
                return Task.CompletedTask;

            // Map standard Keycloak claims to ABP claims
            ClaimMapper.MapStandardClaims(identity);

            // Extract realm roles if enabled
            if (options.UseRealmRoles)
            {
                ClaimMapper.ExtractRealmRoles(identity);
            }

            // Extract resource/client roles if enabled
            if (options.UseResourceRoles)
            {
                ClaimMapper.ExtractResourceRoles(identity, options.ResourceRoleClients);
            }

            // Ensure ABP-compatible role claims
            ClaimMapper.SyncRoleClaims(identity);

            return Task.CompletedTask;
        }

        private static Task HandleAuthenticationFailed(AuthenticationFailedContext ctx)
        {
            var logger = ctx.HttpContext.RequestServices
                .GetRequiredService<ILogger<KeycloakAuthOptions>>();

            logger.LogError(ctx.Exception, "Keycloak JWT authentication failed");
            return Task.CompletedTask;
        }
    }
}
