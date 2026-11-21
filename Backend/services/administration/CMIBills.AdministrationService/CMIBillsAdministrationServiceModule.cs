using CMIBills.AdministrationService.Data;
using CMIBills.AdministrationService.HealthChecks;
using Medallion.Threading;
using Medallion.Threading.Redis;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.OpenApi.Models;
using Prometheus;
using StackExchange.Redis;
using Swashbuckle.AspNetCore.SwaggerUI;
using Volo.Abp;
using Volo.Abp.AspNetCore.Authentication.JwtBearer;
using Volo.Abp.AspNetCore.Authentication.JwtBearer.DynamicClaims;
using Volo.Abp.AspNetCore.MultiTenancy;
using Volo.Abp.AspNetCore.Mvc;
using Volo.Abp.AspNetCore.Mvc.AntiForgery;
using Volo.Abp.AspNetCore.Mvc.UI.MultiTenancy;
using Volo.Abp.AspNetCore.Serilog;
using Volo.Abp.AuditLogging;
using Volo.Abp.AuditLogging.EntityFrameworkCore;
using Volo.Abp.Autofac;
using Volo.Abp.BackgroundJobs.RabbitMQ;
using Volo.Abp.BlobStoring.Database.EntityFrameworkCore;
using Volo.Abp.Caching;
using Volo.Abp.Caching.StackExchangeRedis;
using Volo.Abp.Data;
using Volo.Abp.DistributedLocking;
using Volo.Abp.Emailing;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore.DistributedEvents;
using Volo.Abp.EntityFrameworkCore.Oracle;
using Volo.Abp.EntityFrameworkCore.PostgreSql;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.EventBus.RabbitMq;
using Volo.Abp.FeatureManagement;
using Volo.Abp.FeatureManagement.EntityFrameworkCore;
using Volo.Abp.Identity;
using Volo.Abp.LanguageManagement;
using Volo.Abp.LanguageManagement.EntityFrameworkCore;
using Volo.Abp.LeptonXTheme.Management;
using Volo.Abp.Localization;
using Volo.Abp.Modularity;
using Volo.Abp.MultiTenancy;
using Volo.Abp.OpenIddict;
using Volo.Abp.PermissionManagement;
using Volo.Abp.PermissionManagement.EntityFrameworkCore;
using Volo.Abp.PermissionManagement.HttpApi;
using Volo.Abp.PermissionManagement.Identity;
using Volo.Abp.PermissionManagement.OpenIddict;
using Volo.Abp.Security.Claims;
using Volo.Abp.SettingManagement;
using Volo.Abp.SettingManagement.EntityFrameworkCore;
using Volo.Abp.Studio.Client.AspNetCore;
using Volo.Abp.Swashbuckle;
using Volo.Abp.TextTemplateManagement;
using Volo.Abp.TextTemplateManagement.EntityFrameworkCore;
using Volo.Abp.Uow;
using Volo.Abp.VirtualFileSystem;
using Volo.Saas;
using Volo.Saas.EntityFrameworkCore;

namespace CMIBills.AdministrationService;

[DependsOn(
    typeof(AbpAuditLoggingEntityFrameworkCoreModule),
    typeof(TextTemplateManagementEntityFrameworkCoreModule),
    typeof(SaasEntityFrameworkCoreModule),
    typeof(BlobStoringDatabaseEntityFrameworkCoreModule),
    typeof(AbpPermissionManagementEntityFrameworkCoreModule),
    typeof(AbpFeatureManagementEntityFrameworkCoreModule),
    typeof(AbpSettingManagementEntityFrameworkCoreModule),
    typeof(LanguageManagementEntityFrameworkCoreModule),
    typeof(AbpEntityFrameworkCorePostgreSqlModule),
    typeof(AbpEntityFrameworkCoreOracleModule),
    typeof(AbpOpenIddictProDomainSharedModule),
    typeof(TextTemplateManagementApplicationModule),
    typeof(TextTemplateManagementHttpApiModule),
    typeof(LeptonXThemeManagementApplicationModule),
    typeof(LeptonXThemeManagementHttpApiModule),
    typeof(AbpAspNetCoreMvcUiMultiTenancyModule),
    typeof(CMIBillsAdministrationServiceContractsModule),
    typeof(AbpPermissionManagementApplicationModule),
    typeof(AbpPermissionManagementHttpApiModule),
    typeof(AbpPermissionManagementDomainIdentityModule),
    typeof(AbpPermissionManagementDomainOpenIddictModule),
    typeof(AbpFeatureManagementApplicationModule),
    typeof(AbpFeatureManagementHttpApiModule),
    typeof(AbpSettingManagementApplicationModule),
    typeof(AbpSettingManagementHttpApiModule),
    typeof(AbpAutofacModule),
    typeof(AbpAspNetCoreSerilogModule),
    typeof(AbpSwashbuckleModule),
    typeof(AbpEventBusRabbitMqModule),
    typeof(AbpBackgroundJobsRabbitMqModule),
    typeof(AbpCachingStackExchangeRedisModule),
    typeof(AbpDistributedLockingModule),
    typeof(AbpAspNetCoreAuthenticationJwtBearerModule),
    typeof(AbpIdentityHttpApiClientModule),
    typeof(AbpStudioClientAspNetCoreModule)
)]
public class CMIBillsAdministrationServiceModule : AbpModule
{
    public override void PreConfigureServices(ServiceConfigurationContext context)
    {
        PreConfigure<WebRemoteDynamicClaimsPrincipalContributorOptions>(options =>
        {
            options.IsEnabled = true;
        });
    }

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var configuration = context.Services.GetConfiguration();
        var env = context.Services.GetHostingEnvironment();

        var redis = CreateRedisConnection(configuration);

        ConfigurePII(configuration);
        ConfigureMultiTenancy();
        ConfigureJwtBearer(context, configuration);
        ConfigureCors(context, configuration);
        ConfigureSwagger(context, configuration);
        ConfigureDatabase(context);
        ConfigureDistributedCache(configuration);
        ConfigureDataProtection(context, configuration, redis);
        ConfigureDistributedLock(context, redis);
        ConfigureDistributedEventBus();
        ConfigurePermissionManagement();
        ConfigureFeatureManagement();
        ConfigureSettingManagement();
        ConfigureTextTemplateManagement();
        ConfigureIntegrationServices();
        ConfigureAntiForgery(env);
        ConfigureAutoControllers();
        ConfigureVirtualFileSystem();
        ConfigureDynamicClaims(context);
        ConfigureEmailSender(context);
        ConfigureHealthChecks(context);
        context.Services.TransformAbpClaims();
    }

    public override void OnApplicationInitialization(ApplicationInitializationContext context)
    {
        var app = context.GetApplicationBuilder();
        var env = context.GetEnvironment();
        var configuration = context.GetConfiguration();

        if (env.IsDevelopment())
        {
            app.UseDeveloperExceptionPage();
        }

        app.UseCorrelationId();
        app.UseAbpRequestLocalization();
        //app.UseAbpSecurityHeaders(); //TODO: Enable security headers ??? I suppose no need for an API
        app.UseRouting();
        app.MapAbpStaticAssets();
        app.UseAbpStudioLink();
        app.UseCors();
        app.UseHttpMetrics();
        app.UseAuthentication();
        app.UseMultiTenancy();
        app.UseAuthorization();

        if (IsSwaggerEnabled(configuration))
        {
            app.UseSwagger();
            app.UseAbpSwaggerUI(options => ConfigureSwaggerUI(options, configuration));
        }

        app.UseAbpSerilogEnrichers();
        app.UseAuditing();
        app.UseUnitOfWork();
        app.UseDynamicClaims();
        app.UseConfiguredEndpoints(endpoints =>
        {
            endpoints.MapMetrics();
        });
    }

    public override async Task OnPreApplicationInitializationAsync(ApplicationInitializationContext context)
    {
        using var scope = context.ServiceProvider.CreateScope();
        await MigrateDatabase(scope.ServiceProvider);
    }

    private static async Task MigrateDatabase(IServiceProvider serviceProvider)
    {
        await serviceProvider
            .GetRequiredService<AdministrationServiceRuntimeDatabaseMigrator>()
            .CheckAndApplyDatabaseMigrationsAsync();

        await serviceProvider
            .GetRequiredService<BlobStoringRuntimeDatabaseMigrator>()
            .CheckAndApplyDatabaseMigrationsAsync();
    }

    private ConnectionMultiplexer CreateRedisConnection(IConfiguration configuration)
    {
        return ConnectionMultiplexer.Connect(configuration["Redis:Configuration"]);
    }

    private void ConfigureHealthChecks(ServiceConfigurationContext context)
    {
        context.Services.AddAdministrationServiceHealthChecks();
    }

    private void ConfigureVirtualFileSystem()
    {
        Configure<AbpVirtualFileSystemOptions>(options =>
        {
            options.FileSets.AddEmbedded<CMIBillsAdministrationServiceModule>();
        });
    }

    private void ConfigurePII(IConfiguration configuration)
    {
        if (configuration.GetValue<bool>(configuration["App:EnablePII"] ?? "false"))
        {
            Microsoft.IdentityModel.Logging.IdentityModelEventSource.ShowPII = true;
            Microsoft.IdentityModel.Logging.IdentityModelEventSource.LogCompleteSecurityArtifact = true;
        }
    }

    private void ConfigureMultiTenancy()
    {
        Configure<AbpMultiTenancyOptions>(options =>
        {
            options.IsEnabled = true;
        });
    }

    private void ConfigureJwtBearer(ServiceConfigurationContext context, IConfiguration configuration)
    {
        context.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddAbpJwtBearer(options =>
            {
                options.Authority = configuration["AuthServer:Authority"];
                options.MetadataAddress = configuration["AuthServer:MetaAddress"]!.EnsureEndsWith('/') + ".well-known/openid-configuration";
                options.RequireHttpsMetadata = configuration.GetValue<bool>(configuration["AuthServer:RequireHttpsMetadata"]);
                options.Audience = configuration["AuthServer:Audience"];
            });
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

    private void ConfigureSwagger(ServiceConfigurationContext context, IConfiguration configuration)
    {
        if (IsSwaggerEnabled(configuration))
        {
            context.Services.AddAbpSwaggerGenWithOAuth(
                authority: configuration["AuthServer:Authority"],
                scopes: new Dictionary<string, string>
                {
                    {"AdministrationService", "Administration Service API"}
                },
                options =>
                {
                    options.SwaggerDoc("v1", new OpenApiInfo { Title = "Administration API", Version = "v1" });
                    options.DocInclusionPredicate((_, _) => true);
                    options.CustomSchemaIds(type => type.FullName);
                });
        }
    }

    // private void ConfigureDatabase(ServiceConfigurationContext context)
    // {
    //     Configure<AbpDbConnectionOptions>(options =>
    //     {
    //         options.Databases.Configure(AdministrationServiceDbContext.DatabaseName, database =>
    //         {
    //             database.MappedConnections.Add(AbpPermissionManagementDbProperties.ConnectionStringName);
    //             database.MappedConnections.Add(AbpFeatureManagementDbProperties.ConnectionStringName);
    //             database.MappedConnections.Add(AbpSettingManagementDbProperties.ConnectionStringName);
    //         });

    //         options.Databases.Configure("AuditLoggingService", database =>
    //         {
    //             database.MappedConnections.Add(AbpAuditLoggingDbProperties.ConnectionStringName);
    //         });

    //         options.Databases.Configure("SaasService", database =>
    //         {
    //             database.MappedConnections.Add(SaasDbProperties.ConnectionStringName);
    //         });

    //         options.Databases.Configure("LanguageService", database =>
    //         {
    //             database.MappedConnections.Add(LanguageManagementDbProperties.ConnectionStringName);
    //         });
    //     });

    //     context.Services.AddAbpDbContext<AdministrationServiceDbContext>(options =>
    //     {
    //         options.AddDefaultRepositories();
    //     });

    //     Configure<AbpDbContextOptions>(options =>
    //     {
    //         options.Configure(opts =>
    //         {
    //             /* Sets default DBMS for this service */
    //             opts.UseNpgsql();
    //         });

    //         options.Configure<AdministrationServiceDbContext>(c =>
    //         {
    //             c.UseNpgsql(b =>
    //             {
    //                 b.MigrationsHistoryTable("__AdministrationService_Migrations");
    //             });
    //         });

    //         options.Configure<BlobStoringDbContext>(c =>
    //         {
    //             c.UseNpgsql(b =>
    //             {
    //                 b.MigrationsHistoryTable("__AbpBlobStoring_Migrations");
    //                 b.MigrationsAssembly(typeof(CMIBillsAdministrationServiceModule).Assembly.GetName().Name);
    //             });
    //         });
    //     });

    // }


    private void ConfigureDatabase(ServiceConfigurationContext context)
    {
        var configuration = context.Services.GetConfiguration();
        var useOracle = configuration.GetValue<bool>("Database:Oracle:IsEnabled");

        if (useOracle)
            ConfigureOracleDatabase(context, configuration);
        else
            ConfigurePostgresDatabase(context, configuration);
    }

    private void ConfigurePostgresDatabase(ServiceConfigurationContext context, IConfiguration configuration)
    {
        var connString = configuration.GetConnectionString("AdministrationService");
        if (string.IsNullOrWhiteSpace(connString))
            throw new InvalidOperationException("PostgreSQL connection string is not configured.");

        //  Map ABP module connections
        Configure<AbpDbConnectionOptions>(options =>
        {
            options.Databases.Configure(AdministrationServiceDbContext.DatabaseName, db =>
            {
                db.MappedConnections.Add(AbpPermissionManagementDbProperties.ConnectionStringName);
                db.MappedConnections.Add(AbpFeatureManagementDbProperties.ConnectionStringName);
                db.MappedConnections.Add(AbpSettingManagementDbProperties.ConnectionStringName);
            });

            options.Databases.Configure("AuditLoggingService", db =>
            {
                db.MappedConnections.Add(AbpAuditLoggingDbProperties.ConnectionStringName);
            });

            options.Databases.Configure("SaasService", db =>
            {
                db.MappedConnections.Add(SaasDbProperties.ConnectionStringName);
            });

            options.Databases.Configure("LanguageService", db =>
            {
                db.MappedConnections.Add(LanguageManagementDbProperties.ConnectionStringName);
            });
        });

        //  Register DbContext & repositories
        context.Services.AddAbpDbContext<AdministrationServiceDbContext>(options =>
        {
            options.AddDefaultRepositories();
        });

        // Configure EF Core provider
        Configure<AbpDbContextOptions>(options =>
        {
            options.Configure(opts =>
            {
                opts.UseNpgsql();
            });

            options.Configure<AdministrationServiceDbContext>(c =>
            {
                c.UseNpgsql(b =>
                {
                    b.MigrationsHistoryTable("__AdministrationService_Migrations");
                });
            });

            options.Configure<BlobStoringDbContext>(c =>
            {
                c.UseNpgsql(b =>
                {
                    b.MigrationsHistoryTable("__AbpBlobStoring_Migrations");
                    b.MigrationsAssembly(typeof(CMIBillsAdministrationServiceModule).Assembly.GetName().Name);
                });
            });
        });
    }

    private void ConfigureOracleDatabase(ServiceConfigurationContext context, IConfiguration configuration)
    {
        var connString = configuration.GetConnectionString("Or_AdministrationService");
        if (string.IsNullOrWhiteSpace(connString))
            throw new InvalidOperationException("Oracle connection string is not configured.");

        // Read Oracle version (default to 21)
        var oracleVersion = configuration.GetValue<int?>("Database:Oracle:Version") ?? 21;
        var compatibility = oracleVersion switch
        {
            23 => OracleSQLCompatibility.DatabaseVersion23,
            21 => OracleSQLCompatibility.DatabaseVersion21,
            19 => OracleSQLCompatibility.DatabaseVersion19,
            _ => OracleSQLCompatibility.DatabaseVersion21
        };

        //  Map ABP module connections
        Configure<AbpDbConnectionOptions>(options =>
        {
            options.Databases.Configure("Or_AdministrationService", db =>
            {
                db.MappedConnections.Add(AbpPermissionManagementDbProperties.ConnectionStringName);
                db.MappedConnections.Add(AbpFeatureManagementDbProperties.ConnectionStringName);
                db.MappedConnections.Add(AbpSettingManagementDbProperties.ConnectionStringName);
            });

            options.Databases.Configure("Or_AuditLoggingService", db =>
            {
                db.MappedConnections.Add(AbpAuditLoggingDbProperties.ConnectionStringName);
            });

            options.Databases.Configure("Or_SaasService", db =>
            {
                db.MappedConnections.Add(SaasDbProperties.ConnectionStringName);
            });

            options.Databases.Configure("Or_LanguageService", db =>
            {
                db.MappedConnections.Add(LanguageManagementDbProperties.ConnectionStringName);
            });
        });

        //  Register DbContext & repositories
        context.Services.AddAbpDbContext<AdministrationServiceDbContext>(options =>
        {
            options.AddDefaultRepositories();
        });

        //  Configure EF Core provider
        Configure<AbpDbContextOptions>(options =>
        {
            options.Configure(opts =>
            {
                opts.UseOracle(x => x.UseOracleSQLCompatibility(compatibility));
            });

            options.Configure<AdministrationServiceDbContext>(c =>
            {
                c.DbContextOptions.UseOracle(connString, b =>
                {
                    b.MigrationsHistoryTable("__AdministrationService_Migrations");
                    b.UseOracleSQLCompatibility(compatibility);
                });
            });

            options.Configure<BlobStoringDbContext>(c =>
            {
                c.DbContextOptions.UseOracle(connString, b =>
                {
                    b.MigrationsHistoryTable("__AbpBlobStoring_Migrations");
                    b.UseOracleSQLCompatibility(compatibility);
                    b.MigrationsAssembly(typeof(CMIBillsAdministrationServiceModule).Assembly.GetName().Name);
                });
            });
        });
    }


    private void ConfigureDistributedCache(IConfiguration configuration)
    {
        Configure<AbpDistributedCacheOptions>(options =>
        {
            options.KeyPrefix = configuration["AbpDistributedCache:KeyPrefix"] ?? "";
        });
    }

    private void ConfigureDataProtection(ServiceConfigurationContext context, IConfiguration configuration, IConnectionMultiplexer redis)
    {
        context.Services
            .AddDataProtection()
            .SetApplicationName(configuration["DataProtection:ApplicationName"]!)
            .PersistKeysToStackExchangeRedis(redis, configuration["DataProtection:Keys"]);
    }

    private void ConfigureDistributedLock(ServiceConfigurationContext context, IConnectionMultiplexer redis)
    {
        context.Services.AddSingleton<IDistributedLockProvider>(
            _ => new RedisDistributedSynchronizationProvider(redis.GetDatabase())
        );
    }

    private void ConfigureDistributedEventBus()
    {
        Configure<AbpDistributedEventBusOptions>(options =>
        {
            options.Inboxes.Configure(config =>
            {
                config.UseDbContext<AdministrationServiceDbContext>();
            });

            options.Outboxes.Configure(config =>
            {
                config.UseDbContext<AdministrationServiceDbContext>();
            });
        });
    }

    private void ConfigurePermissionManagement()
    {
        Configure<PermissionManagementOptions>(options =>
        {
            options.IsDynamicPermissionStoreEnabled = true;
        });
    }

    private void ConfigureFeatureManagement()
    {
        Configure<FeatureManagementOptions>(options =>
        {
            options.IsDynamicFeatureStoreEnabled = true;
        });
    }

    private void ConfigureSettingManagement()
    {
        Configure<SettingManagementOptions>(options =>
        {
            options.IsDynamicSettingStoreEnabled = true;
        });
    }

    private void ConfigureTextTemplateManagement()
    {
        Configure<TextTemplateManagementOptions>(options =>
        {
            options.IsDynamicTemplateStoreEnabled = true;
        });
    }

    private void ConfigureIntegrationServices()
    {
        Configure<AbpAspNetCoreMvcOptions>(options =>
        {
            options.ExposeIntegrationServices = true;
        });
    }

    private void ConfigureAutoControllers()
    {
        Configure<AbpAspNetCoreMvcOptions>(options =>
        {
            options
                .ConventionalControllers
                .Create(typeof(CMIBillsAdministrationServiceModule).Assembly, opts =>
                {
                    opts.RemoteServiceName = "AdministrationService";
                    opts.RootPath = "administration";
                });
        });
    }

    private void ConfigureAntiForgery(IWebHostEnvironment env)
    {
        if (env.IsDevelopment())
        {
            Configure<AbpAntiForgeryOptions>(options =>
            {
                /* Disabling ABP's auto anti forgery validation feature, because
                 * when we run the application in "localhost" domain, it will share
                 * the cookies between other applications (like the authentication server)
                 * and anti-forgery validation filter uses the other application's tokens
                 * which will fail the process unnecessarily.
                 */
                options.AutoValidate = false;
            });
        }
    }

    private static void ConfigureSwaggerUI(SwaggerUIOptions options, IConfiguration configuration)
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Administration API");
        options.OAuthClientId(configuration["AuthServer:SwaggerClientId"]);
        options.OAuthScopes("AdministrationService");
    }

    private static bool IsSwaggerEnabled(IConfiguration configuration)
    {
        return bool.Parse(configuration["Swagger:IsEnabled"] ?? "true");
    }

    private void ConfigureDynamicClaims(ServiceConfigurationContext context)
    {
        context.Services.Configure<AbpClaimsPrincipalFactoryOptions>(options =>
        {
            options.IsDynamicClaimsEnabled = true;
        });
    }

    private void ConfigureEmailSender(ServiceConfigurationContext context)
    {
#if DEBUG
        context.Services.Replace(ServiceDescriptor.Singleton<IEmailSender, NullEmailSender>());
#endif
    }
}
