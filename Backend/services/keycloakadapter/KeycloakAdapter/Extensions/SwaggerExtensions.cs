using KeycloakAdapter.Configuration;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;
using Swashbuckle.AspNetCore.SwaggerUI;
using System;
using System.Linq;

namespace KeycloakAdapter.Extensions;

public static class SwaggerExtensions
{
    /// <summary>
    /// Configures Swagger to use Keycloak OAuth2 authentication
    /// </summary>
    public static void AddKeycloakSwaggerSecurity(
        this SwaggerGenOptions options,
        IConfiguration configuration)
    {
        var authOptions = configuration.GetSection("AuthServer:Keycloak").Get<KeycloakAuthOptions>();
        if (authOptions?.Enabled != true)
            return;

        var swaggerOptions = configuration.GetSection("AuthServer:Keycloak:Swagger").Get<KeycloakSwaggerOptions>()
                            ?? new KeycloakSwaggerOptions();

        var uniqueScopes = swaggerOptions.Scopes.Distinct().ToList();
        var scopeDict = uniqueScopes.ToDictionary(s => s, s => $"{s} scope");

        //var scopeDict = swaggerOptions.Scopes.ToDictionary(s => s, s => $"{s} scope");

        options.AddSecurityDefinition("oauth2", new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.OAuth2,
            Flows = new OpenApiOAuthFlows
            {
                AuthorizationCode = new OpenApiOAuthFlow
                {
                    AuthorizationUrl = new Uri($"{authOptions.Authority}/protocol/openid-connect/auth"),
                    TokenUrl = new Uri($"{authOptions.Authority}/protocol/openid-connect/token"),
                    Scopes = scopeDict
                }
            },
            Description = "Keycloak OAuth2 Authentication"
        });

        options.AddSecurityRequirement(new OpenApiSecurityRequirement
        {
            {
                new OpenApiSecurityScheme
                {
                    Reference = new OpenApiReference
                    {
                        Type = ReferenceType.SecurityScheme,
                        Id = "oauth2"
                    }
                },
                uniqueScopes.ToArray()
            }
        });
    }

    /// <summary>
    /// Configures Swagger UI to use Keycloak OAuth2
    /// </summary>
    public static void UseKeycloakSwaggerUI(
        this SwaggerUIOptions options,
        IConfiguration configuration)
    {
        var authOptions = configuration.GetSection("AuthServer:Keycloak").Get<KeycloakAuthOptions>();
        if (authOptions?.Enabled != true)
            return;

        var swaggerOptions = configuration.GetSection("AuthServer:Keycloak:Swagger").Get<KeycloakSwaggerOptions>()
                            ?? new KeycloakSwaggerOptions();

        options.OAuthClientId(authOptions.ClientId);

        if (!string.IsNullOrEmpty(authOptions.ClientSecret))
        {
            options.OAuthClientSecret(authOptions.ClientSecret);
        }

        if (swaggerOptions.UsePkce)
        {
            options.OAuthUsePkce();
        }

        options.OAuthScopes(swaggerOptions.Scopes.Distinct().ToArray());
    }
}