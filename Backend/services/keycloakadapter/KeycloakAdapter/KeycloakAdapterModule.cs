using KeycloakAdapter.Configuration;
using KeycloakAdapter.CurrentUser;
using KeycloakAdapter.Data;
using KeycloakAdapter.Extensions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Application;
using Volo.Abp.AspNetCore.Mvc;
using Volo.Abp.AutoMapper;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.Modularity;
using Volo.Abp.Security.Claims;

namespace KeycloakAdapter;

[DependsOn(
    typeof(KeycloakAdapterContractsModule),
    typeof(AbpDddApplicationModule),
    typeof(AbpAutoMapperModule),
    typeof(AbpAspNetCoreMvcModule),
    typeof(AbpEntityFrameworkCoreModule)
)]
public class KeycloakAdapterModule : AbpModule
{
    public override void PreConfigureServices(ServiceConfigurationContext context)
    {
        PreConfigure<IMvcBuilder>(mvcBuilder =>
        {
            mvcBuilder.AddApplicationPartIfNotExists(typeof(KeycloakAdapterModule).Assembly);
        });
    }
    
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddAutoMapperObjectMapper<KeycloakAdapterModule>();
        Configure<AbpAutoMapperOptions>(options =>
        {
            options.AddMaps<KeycloakAdapterModule>(validate: true);
        });
        
        context.Services.AddAbpDbContext<KeycloakAdapterDbContext>(options =>
        {
            options.AddDefaultRepositories<IKeycloakAdapterDbContext>(includeAllEntities: true);

            /* Add custom repositories here. Example:
             * options.AddRepository<Question, EfCoreQuestionRepository>();
             * 
             * 
             * 
             */

            var configuration = context.Services.GetConfiguration();
            // Configure Keycloak options from appsettings
            Configure<KeycloakAuthOptions>(configuration.GetSection("AuthServer:Keycloak"));

            // Add AutoMapper
            context.Services.AddAutoMapperObjectMapper<KeycloakAdapterModule>();
            Configure<AbpAutoMapperOptions>(options =>
            {
                options.AddMaps<KeycloakAdapterModule>(validate: true);
            });

            // Configure Keycloak authentication
            var keycloakOptions = configuration.GetSection("AuthServer:Keycloak").Get<KeycloakAuthOptions>();

            if (keycloakOptions?.Enabled == true)
            {
                context.Services.AddKeycloakAuthentication(keycloakOptions);
                context.Services.AddKeycloakAuthorization();

                // Register custom current user for Keycloak claims
                context.Services.AddTransient<IAbpClaimsPrincipalContributor, KeycloakClaimsPrincipalContributor>();
            }

            // Configure dynamic claims
            Configure<AbpClaimsPrincipalFactoryOptions>(options =>
            {
                options.IsDynamicClaimsEnabled = true;
            });
        });
    }
}
