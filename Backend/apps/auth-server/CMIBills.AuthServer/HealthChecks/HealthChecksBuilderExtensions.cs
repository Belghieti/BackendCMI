using HealthChecks.UI.Client;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Configuration;

namespace CMIBills.AuthServer.HealthChecks;

public static class HealthChecksBuilderExtensions
{
    public static void AddAuthServerHealthChecks(this IServiceCollection services)
    {
        var configuration = services.GetConfiguration();

        var isEnabled = configuration.GetValue<bool>("App:HealthCheck:IsEnabled", true);

        if (!isEnabled)
        {
            return;
        }

        // Add your health checks here
        var healthChecksBuilder = services.AddHealthChecks();

        var healthCheckUrl = configuration["App:HealthCheckUrl"];

        if (string.IsNullOrEmpty(healthCheckUrl))
        {
            healthCheckUrl = "/health-status";
        }

        services.ConfigureHealthCheckEndpoint(healthCheckUrl);

        var pollingInterval = configuration.GetValue<int>("App:HealthCheck:PollingInterval", 3600);

        var healthChecksUiBuilder = services.AddHealthChecksUI(settings =>
        {
            settings.SetEvaluationTimeInSeconds(pollingInterval);
            settings.AddHealthCheckEndpoint("AuthServer Health Status", configuration["App:HealthUiCheckUrl"] ?? healthCheckUrl);
        });

        // Set your HealthCheck UI Storage here
        healthChecksUiBuilder.AddInMemoryStorage();

        services.MapHealthChecksUiEndpoints(options =>
        {
            options.UIPath = "/health-ui";
            options.ApiPath = "/health-api";
        });
    }

    private static IServiceCollection ConfigureHealthCheckEndpoint(this IServiceCollection services, string path)
    {
        services.Configure<AbpEndpointRouterOptions>(options =>
        {
            options.EndpointConfigureActions.Add(endpointContext =>
            {
                endpointContext.Endpoints.MapHealthChecks(
                    new PathString(path.EnsureStartsWith('/')),
                    new HealthCheckOptions
                    {
                        Predicate = _ => true,
                        ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse,
                        AllowCachingResponses = false,
                    });
            });
        });

        return services;
    }

    private static IServiceCollection MapHealthChecksUiEndpoints(this IServiceCollection services, Action<global::HealthChecks.UI.Configuration.Options>? setupOption = null)
    {
        services.Configure<AbpEndpointRouterOptions>(routerOptions =>
        {
            routerOptions.EndpointConfigureActions.Add(endpointContext =>
            {
                endpointContext.Endpoints.MapHealthChecksUI(setupOption);
            });
        });

        return services;
    }
}
