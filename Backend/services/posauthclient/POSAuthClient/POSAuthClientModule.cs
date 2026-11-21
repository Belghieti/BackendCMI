using CMIBills.Authentication.POS.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using POSAuthClient.Authentication;
using POSAuthClient.Authorization;
using POSAuthClient.Data;
using POSAuthClient.Models;
using System;
using System.Linq;
using Volo.Abp;
using Volo.Abp.Application;
using Volo.Abp.AspNetCore;
using Volo.Abp.AspNetCore.Mvc;
using Volo.Abp.AutoMapper;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.Modularity;

namespace POSAuthClient;

[DependsOn(
    typeof(POSAuthClientContractsModule),
    typeof(AbpDddApplicationModule),
    typeof(AbpAutoMapperModule),
    typeof(AbpAspNetCoreMvcModule),
    typeof(AbpEntityFrameworkCoreModule),
    typeof(AbpAspNetCoreModule)
)]
public class POSAuthClientModule : AbpModule
{
    public override void PreConfigureServices(ServiceConfigurationContext context)
    {
        var configuration = context.Services.GetConfiguration();

    }

    //public override void ConfigureServices(ServiceConfigurationContext context)
    //{
    //    var configuration = context.Services.GetConfiguration();

    //    // Configure AutoMapper
    //    context.Services.AddAutoMapperObjectMapper<POSAuthClientModule>();
    //    Configure<AbpAutoMapperOptions>(options =>
    //    {
    //        options.AddMaps<POSAuthClientModule>(validate: true);
    //    });

    //    // Configure DbContext
    //    context.Services.AddAbpDbContext<POSAuthClientDbContext>(options =>
    //    {
    //        options.AddDefaultRepositories(includeAllEntities: true);

    //        /* Add custom repositories here. Example:
    //         * options.AddRepository<Question, EfCoreQuestionRepository>();
    //         */
    //    });

    //    context.Services.Configure<POSAuthenticationServiceOptions>(
    //        configuration.GetSection(POSAuthenticationServiceOptions.ConfigPath)
    //    );


    //    // HttpContextAccessor (required for DualAuthHandler)
    //    context.Services.AddHttpContextAccessor();

    //    // Configure Authentication
    //    context.Services.AddAuthentication()
    //        .AddScheme<POSAuthenticationOptions, POSAuthenticationHandler>(
    //            POSAuthenticationOptions.DefaultScheme,
    //            POSAuthenticationOptions.DisplayName,
    //            options => { });

    //    // Register DualAuth handler
    //    context.Services.AddSingleton<IAuthorizationHandler, DualAuthHandler>();

    //    // Configure Authorization Policies
    //    context.Services.AddAuthorization(options =>
    //    {
    //        // Policy for dual authentication (User + POS)
    //        options.AddPolicy("DualAuth", policy =>
    //        {
    //            policy.AuthenticationSchemes.Add("Bearer");
    //            policy.AuthenticationSchemes.Add(POSAuthenticationOptions.DefaultScheme); 
    //            policy.RequireAuthenticatedUser();
    //            policy.Requirements.Add(new DualAuthRequirement());
    //        });
    //    });
    //}



    //public override void ConfigureServices(ServiceConfigurationContext context)
    //{
    //    var configuration = context.Services.GetConfiguration();

    //    // Configure AutoMapper
    //    context.Services.AddAutoMapperObjectMapper<POSAuthClientModule>();
    //    Configure<AbpAutoMapperOptions>(options =>
    //    {
    //        options.AddMaps<POSAuthClientModule>(validate: true);
    //    });

    //    // Configure DbContext
    //    context.Services.AddAbpDbContext<POSAuthClientDbContext>(options =>
    //    {
    //        options.AddDefaultRepositories(includeAllEntities: true);
    //    });

    //    context.Services.Configure<POSAuthenticationServiceOptions>(
    //        configuration.GetSection(POSAuthenticationServiceOptions.ConfigPath)
    //    );

    //    // HttpContextAccessor (required for DualAuthHandler)
    //    context.Services.AddHttpContextAccessor();

    //    // Configure JWT Bearer Authentication (for User tokens)
    //    // Fix the audience validation issue
    //    context.Services.Configure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
    //    {
    //        // Make audience validation optional if your tokens don't include 'aud'
    //        // OR specify the expected audience
    //        options.TokenValidationParameters = new TokenValidationParameters
    //        {
    //            ValidateAudience = false, // Set to true if you have audience in token
    //            ValidateIssuer = true,
    //            ValidateLifetime = true,
    //            ValidateIssuerSigningKey = true,
    //            ClockSkew = TimeSpan.FromMinutes(5) // Allow 5 min clock skew
    //        };

    //        // If you want to require audience, uncomment and configure:
    //        // options.TokenValidationParameters.ValidAudience = "YourExpectedAudience";
    //        // options.TokenValidationParameters.ValidateAudience = true;
    //    });

    //    // Configure POS Authentication
    //    context.Services.AddAuthentication()
    //        .AddScheme<POSAuthenticationOptions, POSAuthenticationHandler>(
    //            POSAuthenticationOptions.DefaultScheme,
    //            POSAuthenticationOptions.DisplayName,
    //            options => { });

    //    // Register DualAuth handler
    //    context.Services.AddSingleton<IAuthorizationHandler, DualAuthHandler>();

    //    // Configure Authorization Policies
    //    context.Services.AddAuthorization(options =>
    //    {
    //        // Policy for dual authentication - REQUIRES both schemes
    //        options.AddPolicy("DualAuth", policy =>
    //        {
    //            // This policy requires BOTH authentication schemes to succeed
    //            policy.AddAuthenticationSchemes(
    //                JwtBearerDefaults.AuthenticationScheme,
    //                POSAuthenticationOptions.DefaultScheme
    //            );
    //            policy.RequireAuthenticatedUser();
    //            policy.Requirements.Add(new DualAuthRequirement());
    //        });

    //        // Optional: POS-only policy
    //        options.AddPolicy("POSOnly", policy =>
    //        {
    //            policy.AddAuthenticationSchemes(POSAuthenticationOptions.DefaultScheme);
    //            policy.RequireAuthenticatedUser();
    //        });

    //        // Optional: User-only policy
    //        options.AddPolicy("UserOnly", policy =>
    //        {
    //            policy.AddAuthenticationSchemes(JwtBearerDefaults.AuthenticationScheme);
    //            policy.RequireAuthenticatedUser();
    //        });
    //    });
    //}


    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var configuration = context.Services.GetConfiguration();

        // Configure AutoMapper
        context.Services.AddAutoMapperObjectMapper<POSAuthClientModule>();
        Configure<AbpAutoMapperOptions>(options =>
        {
            options.AddMaps<POSAuthClientModule>(validate: true);
        });

        // Configure DbContext
        context.Services.AddAbpDbContext<POSAuthClientDbContext>(options =>
        {
            options.AddDefaultRepositories(includeAllEntities: true);
        });

        context.Services.Configure<POSAuthenticationServiceOptions>(
            configuration.GetSection(POSAuthenticationServiceOptions.ConfigPath)
        );

        // Configure Conditional Authorization Options
        context.Services.Configure<ConditionalAuthorizationOptions>(
            configuration.GetSection(ConditionalAuthorizationOptions.ConfigPath)
        );

        // HttpContextAccessor (required for DualAuthHandler)
        context.Services.AddHttpContextAccessor();

        // Configure JWT Bearer Authentication (for User tokens)
        // Fix the audience validation issue
        context.Services.Configure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateAudience = true, // Set to true if you have audience in token
                ValidateIssuer = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ClockSkew = TimeSpan.FromMinutes(5) // Allow 5 min clock skew
            };
        });

        // Configure Authentication Schemes
        context.Services.AddAuthentication()
            // POS Authentication
            .AddScheme<POSAuthenticationOptions, POSAuthenticationHandler>(
                POSAuthenticationOptions.DefaultScheme,
                POSAuthenticationOptions.DisplayName,
                options => { })
            // Dual Authentication (User + POS combined)
            .AddScheme<DualAuthenticationOptions, DualAuthenticationHandler>(
                DualAuthenticationOptions.DefaultScheme,
                DualAuthenticationOptions.DisplayName,
                options => { })
            // Conditional Payment Authentication (optional User + optional Terminal, fail-closed on invalid)
            .AddScheme<ConditionalAuthenticationOptions, ConditionalAuthenticationHandler>(
                ConditionalAuthenticationOptions.DefaultScheme,
                ConditionalAuthenticationOptions.DisplayName,
                options => { });

        // Configure Authorization Policies
        context.Services.AddAuthorization(options =>
        {
            // Policy for dual authentication - uses the DualAuth scheme that checks both
            options.AddPolicy("DualAuth", policy =>
            {
                policy.AddAuthenticationSchemes(DualAuthenticationOptions.DefaultScheme);
                policy.RequireAuthenticatedUser();
            });

            // Optional: POS-only policy
            options.AddPolicy("POSOnly", policy =>
            {
                policy.AddAuthenticationSchemes(POSAuthenticationOptions.DefaultScheme);
                policy.RequireAuthenticatedUser();
            });

            // Optional: User-only policy
            options.AddPolicy("UserOnly", policy =>
            {
                policy.AddAuthenticationSchemes(JwtBearerDefaults.AuthenticationScheme);
                policy.RequireAuthenticatedUser();
            });
        });

        // Register DualAuthPolicyProvider to handle DualAuth_* policies dynamically
        // This enables [RequireDualAuth(Permission)] to work generically without manual registration
        
        // First, try to remove any existing IAuthorizationPolicyProvider registration
        var existingDescriptor = context.Services.FirstOrDefault(d => d.ServiceType == typeof(IAuthorizationPolicyProvider));
        if (existingDescriptor != null)
        {
            context.Services.Remove(existingDescriptor);
        }
        
        // Then add our custom provider
        context.Services.AddSingleton<IAuthorizationPolicyProvider, DualAuthPolicyProvider>();

        // Register DualAuthHandler to handle DualAuthRequirement
        context.Services.AddSingleton<IAuthorizationHandler, DualAuthHandler>();

        // Register ConditionalPaymentAuthHandler to handle ConditionalPaymentAuthRequirement
        // (permissive data-driven payment auth; permission enforced only when a user is authenticated)
        context.Services.AddSingleton<IAuthorizationHandler, ConditionalPaymentAuthHandler>();
    }
}