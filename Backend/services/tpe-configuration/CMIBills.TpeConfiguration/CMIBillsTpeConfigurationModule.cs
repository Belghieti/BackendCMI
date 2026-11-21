using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp;
using Volo.Abp.AspNetCore.Mvc;
using Volo.Abp.Modularity;
using Volo.Abp.Swashbuckle;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore.PostgreSql;
using Volo.Abp.Uow;
using Volo.Abp.Castle.DynamicProxy;
using CMIBills.TpeConfiguration.Data;
using CMIBills.TpeConfiguration.TpeConfiguration;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;

namespace CMIBills.TpeConfiguration;

[DependsOn(
    typeof(AbpAspNetCoreMvcModule),
    typeof(AbpSwashbuckleModule),
    typeof(AbpEntityFrameworkCoreModule),
    typeof(AbpEntityFrameworkCorePostgreSqlModule)
)]
public class CMIBillsTpeConfigurationModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var configuration = context.Services.GetConfiguration();
        var hostingEnvironment = context.Services.GetHostingEnvironment();

        Configure<AbpAspNetCoreMvcOptions>(options =>
        {
            options.ConventionalControllers.Create(typeof(CMIBillsTpeConfigurationModule).Assembly);
        });

        // Configuration pour utiliser Newtonsoft.Json au lieu de System.Text.Json
        context.Services.Configure<Microsoft.AspNetCore.Mvc.JsonOptions>(options =>
        {
            options.JsonSerializerOptions.PropertyNamingPolicy = null; // Garder les noms de propriétés tels quels
        });

        // Configuration de la base de données
        context.Services.AddAbpDbContext<TpeConfigurationDbContext>(options =>
        {
            options.AddDefaultRepositories(includeAllEntities: true);
        });

        // Configuration Entity Framework
        // La configuration de la base de données est gérée dans le DbContext

        // Configuration Swagger
        context.Services.AddSwaggerGen(c =>
        {
            c.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
            {
                Title = "TPE Configuration API",
                Version = "v1",
                Description = "TPE Configuration Service API"
            });
        });
    }

    public override void OnApplicationInitialization(ApplicationInitializationContext context)
    {
        var app = context.GetApplicationBuilder();
        var env = context.GetEnvironment();

        if (env.IsDevelopment())
        {
            app.UseDeveloperExceptionPage();
        }

        app.UseAbpRequestLocalization();
        app.UseRouting();
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseSwagger();
        app.UseSwaggerUI();
        app.UseConfiguredEndpoints();
    }
}