using System;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Rewrite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Volo.Abp;
using Volo.Abp.AspNetCore.Mvc;
using Volo.Abp.Autofac;
using Volo.Abp.Modularity;
using Volo.Abp.AspNetCore.Serilog;
using Swashbuckle.AspNetCore.SwaggerUI;
using Volo.Abp.Studio.Client.AspNetCore;
using Volo.Abp.Swashbuckle;
using Yarp.ReverseProxy.Configuration;
using Volo.Abp.AspNetCore.MultiTenancy;
using Volo.Abp.MultiTenancy;
using CMIBills.WebGateway.HealthChecks;
using CMIBills.WebGateway.Utils;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;

namespace CMIBills.WebGateway;

[DependsOn(
    typeof(AbpAutofacModule),
    typeof(AbpAspNetCoreSerilogModule),
    typeof(AbpSwashbuckleModule),
    typeof(AbpAspNetCoreMvcModule),
    typeof(AbpAspNetCoreMultiTenancyModule),
    typeof(AbpStudioClientAspNetCoreModule)
)]
public class CMIBillsWebGatewayModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var configuration = context.Services.GetConfiguration();

        ConfigureCors(context, configuration);
        ConfigureMultiTenancy();
        ConfigureSwagger(context, configuration);
        ConfigureYarp(context, configuration);
        ConfigureHealthChecks(context);
        ConfigureRateLimiter(context, configuration);
    }

    private void ConfigureRateLimiter(ServiceConfigurationContext context, IConfiguration configuration)
    {
        context.Services.AddGatewayRateLimiter(configuration);
    }

    public override void OnApplicationInitialization(ApplicationInitializationContext context)
    {
        var app = context.GetApplicationBuilder();
        var env = context.GetEnvironment();
        var configuration = context.GetConfiguration();
        var proxyConfig = app.ApplicationServices.GetRequiredService<IProxyConfigProvider>().GetConfig();
        var healthCheckUrl = configuration["App:HealthCheckUrl"];
        if (string.IsNullOrEmpty(healthCheckUrl))
        {
            healthCheckUrl = "/health-status";
        }

        var healthChecksEnabled = configuration.GetValue<bool>("App:HealthCheck:IsEnabled", true);

        if (env.IsDevelopment())
        {
            app.UseDeveloperExceptionPage();
        }
        else
        {
            // Prod: never leak stack traces on unhandled errors (QID 150042)
            app.UseExceptionHandler(errorApp =>
            {
                errorApp.Run(async context =>
                {
                    context.Response.StatusCode = 500;
                    context.Response.ContentType = "application/json";
                    await context.Response.WriteAsync("{\"error\":\"An unexpected error occurred.\"}");
                });
            });
        }

        app.UseRouting();

        // Security response headers (QID 48131 Referrer-Policy, 48001 CSP report-only, + hardening).
        // F-48/F-28 (block /health-ui + /health-api dashboards) and F-50 (block /demo) are folded into
        // this same middleware; release's headers are kept as-is (more complete than the security branch).
        app.Use(async (context, next) =>
        {
            context.Response.OnStarting(() =>
            {
                var headers = context.Response.Headers;
                headers["X-Content-Type-Options"] = "nosniff";
                headers["X-Frame-Options"] = "SAMEORIGIN";
                headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
                headers["Content-Security-Policy-Report-Only"] =
                    "default-src 'self'; object-src 'none'; frame-ancestors 'self'; form-action 'self'";
                return Task.CompletedTask;
            });

            // F-48/F-28: the detailed health dashboards (/health-ui, /health-api) enumerate every backend
            //   check (hosts, DB names, dependency states) anonymously. Keep /health-status (the liveness
            //   probe) public; 404 the dashboards.
            // F-50: block ABP template "Demo" controllers (api/{service}/demo/*) — 404 any "demo" segment.
            var path = context.Request.Path;
            if (path.StartsWithSegments("/health-ui") || path.StartsWithSegments("/health-api"))
            {
                context.Response.StatusCode = 404;
                return;
            }

            var pv = path.Value;
            if (!string.IsNullOrEmpty(pv)
                && pv.Split('/', StringSplitOptions.RemoveEmptyEntries)
                     .Any(s => string.Equals(s, "demo", StringComparison.OrdinalIgnoreCase)))
            {
                context.Response.StatusCode = 404;
                return;
            }

            await next();
        });

        app.UseRateLimiter();
        app.MapAbpStaticAssets();
        app.UseAbpStudioLink();
        app.UseCors();
        app.UseAuthorization();

        if (IsSwaggerEnabled(configuration))
        {
            app.UseSwagger();
            app.UseAbpSwaggerUI(options => { ConfigureSwaggerUI(proxyConfig, options, configuration); });
            app.UseRewriter(CreateSwaggerRewriteOptions());
        }

        if (healthChecksEnabled)
        {
            app.UseHealthChecksUI(options =>
            {
                options.UIPath = "/health-ui";
                options.ApiPath = "/health-api";
            });
        }

        app.UseAbpSerilogEnrichers();
        app.UseEndpoints(endpoints =>
            {
                    endpoints.MapReverseProxy();

                if (healthChecksEnabled)
                {
                    endpoints.MapHealthChecks(healthCheckUrl, new HealthCheckOptions
                    {
                        Predicate = _ => true,
                        ResponseWriter = async (context, report) =>
                        {
                            context.Response.ContentType = "application/json; charset=utf-8";
                            var result = JsonSerializer.Serialize(new
                            {
                                status = report.Status.ToString(),
                                checks = report.Entries.Select(e => new
                                {
                                    name = e.Key,
                                    status = e.Value.Status.ToString(),
                                    description = e.Value.Description ?? "No description",
                                    data = e.Value.Data
                                }),
                                totalDuration = report.TotalDuration.ToString()
                            });

                            await context.Response.WriteAsync(result);
                        }
                    });
                }
            }
        );
    }

    private void ConfigureMultiTenancy()
    {
        Configure<AbpMultiTenancyOptions>(options =>
        {
            options.IsEnabled = true;
        });
    }

    private void ConfigureYarp(ServiceConfigurationContext context, IConfiguration configuration)
    {
        context.Services.AddReverseProxy()
            .LoadFromConfig(configuration.GetSection("ReverseProxy"))
            .AddConfigFilter<WebGatewayConfigFilter>();
    }

    private void ConfigureHealthChecks(ServiceConfigurationContext context)
    {
        context.Services.AddWebGatewayHealthChecks();
    }

    private void ConfigureCors(ServiceConfigurationContext context, IConfiguration configuration)
    {
        var corsOrigins = configuration["App:CorsOrigins"];
        context.Services.AddCors(options =>
        {
            options.AddDefaultPolicy(builder =>
            {
                if (!corsOrigins.IsNullOrEmpty())
                {
                    builder
                        .WithOrigins(
                            corsOrigins!
                                .Split(",", StringSplitOptions.RemoveEmptyEntries)
                                .Select(o => o.RemovePostFix("/"))
                                .ToArray()
                        )
                        .WithAbpExposedHeaders()
                        .SetIsOriginAllowedToAllowWildcardSubdomains()
                        .AllowAnyHeader()
                        .AllowAnyMethod()
                        .AllowCredentials();
                }
            });
        });
    }

    private static bool IsSwaggerEnabled(IConfiguration configuration)
    {
        return bool.Parse(configuration["Swagger:IsEnabled"] ?? "true");
    }

    private void ConfigureSwagger(ServiceConfigurationContext context, IConfiguration configuration)
    {
        if (IsSwaggerEnabled(configuration))
        {
            context.Services.AddAbpSwaggerGen();
        }
    }

    private static void ConfigureSwaggerUI(
        IProxyConfig proxyConfig,
        SwaggerUIOptions options,
        IConfiguration configuration)
    {
        foreach (var cluster in proxyConfig.Clusters)
        {
            options.SwaggerEndpoint($"/swagger-json/{cluster.ClusterId}/swagger/v1/swagger.json", $"{cluster.ClusterId} API");
        }

        options.OAuthClientId(configuration["AuthServer:SwaggerClientId"]);
        options.OAuthScopes(
            "Authentication",
            "POSAuthentication",
            "Notification",
            "Integration",
            "Creances",
            "MerchantConfiguration",
            "Reconciliation",
            "Payment",
            "AdministrationService",
            "AuthServer",
            "SaasService",
            "AuditLoggingService",
            "GdprService",
            "FileManagementService",
            "LanguageService",
            "IdentityService",
            "CmiPayment"
        );
    }

    private static RewriteOptions CreateSwaggerRewriteOptions()
    {
        var rewriteOptions = new RewriteOptions();
        rewriteOptions.AddRedirect("^(|\\|\\s+)$", "/swagger"); // Regex for "/" and "" (whitespace)
        return rewriteOptions;
    }
}