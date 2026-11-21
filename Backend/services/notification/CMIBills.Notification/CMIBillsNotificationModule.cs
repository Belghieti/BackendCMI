using CMIBills.Notification.Authentication;
using CMIBills.Notification.Config;
using CMIBills.Notification.Data;
using CMIBills.Notification.Grpc.Interceptors;
using CMIBills.Notification.HealthChecks;
using Medallion.Threading;
using Medallion.Threading.Redis;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using Prometheus;
using StackExchange.Redis;
using Swashbuckle.AspNetCore.SwaggerUI;
using Volo.Abp;
using Volo.Abp.AspNetCore.ExceptionHandling;
using Volo.Abp.AspNetCore.MultiTenancy;
using Volo.Abp.AspNetCore.Mvc;
using Volo.Abp.AspNetCore.Mvc.AntiForgery;
using Volo.Abp.AspNetCore.Mvc.UI.MultiTenancy;
using Volo.Abp.AspNetCore.Serilog;
using Volo.Abp.AuditLogging;
using Volo.Abp.AuditLogging.EntityFrameworkCore;
using Volo.Abp.Autofac;
using Volo.Abp.AutoMapper;
using Volo.Abp.BackgroundJobs.RabbitMQ;
using Volo.Abp.BlobStoring.Database.EntityFrameworkCore;
using Volo.Abp.Caching;
using Volo.Abp.Caching.StackExchangeRedis;
using Volo.Abp.Data;
using Volo.Abp.DistributedLocking;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore.DistributedEvents;
using Volo.Abp.EntityFrameworkCore.Oracle;
using Volo.Abp.EntityFrameworkCore.PostgreSql;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.EventBus.RabbitMq;
using Volo.Abp.FeatureManagement;
using Volo.Abp.FeatureManagement.EntityFrameworkCore;
using Volo.Abp.Http.Client;
using Volo.Abp.LanguageManagement;
using Volo.Abp.LanguageManagement.EntityFrameworkCore;
using Volo.Abp.Modularity;
using Volo.Abp.MultiTenancy;
using Volo.Abp.PermissionManagement;
using Volo.Abp.PermissionManagement.EntityFrameworkCore;
using Volo.Abp.Security.Claims;
using Volo.Abp.SettingManagement;
using Volo.Abp.SettingManagement.EntityFrameworkCore;
using Volo.Abp.Studio.Client.AspNetCore;
using Volo.Abp.Swashbuckle;
using Volo.Abp.Uow;
using Volo.Abp.VirtualFileSystem;
using Volo.Saas;
using Volo.Saas.EntityFrameworkCore;

namespace CMIBills.Notification;

[DependsOn(
    typeof(BlobStoringDatabaseEntityFrameworkCoreModule),
    typeof(AbpSettingManagementEntityFrameworkCoreModule),
    typeof(AbpEntityFrameworkCorePostgreSqlModule),
    typeof(AbpEntityFrameworkCoreOracleModule),
    typeof(LanguageManagementEntityFrameworkCoreModule),
    typeof(AbpPermissionManagementEntityFrameworkCoreModule),
    typeof(AbpFeatureManagementEntityFrameworkCoreModule),
    typeof(AbpAuditLoggingEntityFrameworkCoreModule),
    typeof(SaasEntityFrameworkCoreModule),
    typeof(CMIBillsNotificationContractsModule),
    typeof(AbpAutofacModule),
    typeof(AbpAspNetCoreSerilogModule),
    typeof(AbpSwashbuckleModule),
    typeof(AbpAspNetCoreMvcUiMultiTenancyModule),
    typeof(AbpAspNetCoreMvcModule),
    typeof(AbpEventBusRabbitMqModule),
    typeof(AbpBackgroundJobsRabbitMqModule),
    typeof(AbpCachingStackExchangeRedisModule),
    typeof(AbpDistributedLockingModule),
    typeof(AbpStudioClientAspNetCoreModule),
    typeof(AbpHttpClientModule)
    )]
public class CMIBillsNotificationModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var configuration = context.Services.GetConfiguration();
        var env = context.Services.GetHostingEnvironment();
        
        var redis = CreateRedisConnection(configuration);

        ConfigurePII(configuration);
        ConfigureMultiTenancy();
        ConfigureJwtBearer(context, configuration);
        ConfigureServiceApiKeyAuth(context);
        ConfigureCors(context, configuration);
        ConfigureSwagger(context, configuration);
        ConfigureDatabase(context);
        ConfigureDistributedCache(configuration);
        ConfigureDataProtection(context, configuration, redis);
        ConfigureDistributedLock(context, redis);
        ConfigureDistributedEventBus();
        ConfigureIntegrationServices();
        ConfigureAntiForgery(env);
        ConfigureVirtualFileSystem();
        ConfigureObjectMapper(context);
        ConfigureAutoControllers();
        ConfigureDynamicClaims(context);
        ConfigureHealthChecks(context);
        
        context.Services.TransformAbpClaims();

        context.Services.Configure<NtfyServerOptions>(configuration.GetSection("NtfyServer"));

        Configure<AbpExceptionHandlingOptions>(options =>
        {
            options.SendExceptionsDetailsToClients = false; // F-19: no internal exception details to clients
            options.SendStackTraceToClients = false;
        });
        ConfigureGrpcServer(context);
        //ConfigureGrpcClients(context);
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
        app.MapAbpStaticAssets();
        app.UseAbpStudioLink();
        app.UseCors();
        app.UseRouting();
        app.UseHttpMetrics();
        app.UseAuthentication();
        app.UseMultiTenancy();
        app.UseAuthorization();

        if (IsSwaggerEnabled(configuration))
        {
            app.UseSwagger();
            app.UseAbpSwaggerUI(options => { ConfigureSwaggerUI(options, configuration); });
        }
        
        app.UseAbpSerilogEnrichers();
        app.UseAuditing();
        app.UseUnitOfWork();
        app.UseDynamicClaims();
        app.UseConfiguredEndpoints(endpoints =>
        {
            endpoints.MapMetrics();
            endpoints.MapGrpcService<CMIBills.Notification.Grpc.OutBound.Services.NotificationGrpcService>();
        });
    }
    
    public override async Task OnPreApplicationInitializationAsync(ApplicationInitializationContext context)
    {
        using var scope = context.ServiceProvider.CreateScope();
        await scope.ServiceProvider
            .GetRequiredService<NotificationRuntimeDatabaseMigrator>()
            .CheckAndApplyDatabaseMigrationsAsync();
    }
    
    private ConnectionMultiplexer CreateRedisConnection(IConfiguration configuration)
    {
        return ConnectionMultiplexer.Connect(configuration["Redis:Configuration"]);
    }

    private void ConfigureHealthChecks(ServiceConfigurationContext context)
    {
        context.Services.AddNotificationHealthChecks();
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

    private void ConfigureServiceApiKeyAuth(ServiceConfigurationContext context)
    {
        // Added ALONGSIDE the existing AddAbpJwtBearer scheme (does not replace JWT).
        // Internal service-to-service calls authenticate via the X-Internal-Api-Key header.
        context.Services.AddAuthentication()
            .AddScheme<ServiceApiKeyOptions, ServiceApiKeyHandler>(
                ServiceApiKeyHandler.SchemeName, null);

        // Policy: valid service API key (client_type=service) OR an authenticated user
        // holding the Notification.Send ABP permission. NO global FallbackPolicy is added.
        Configure<AuthorizationOptions>(options =>
        {
            options.AddPolicy(NotificationInternalServiceRequirement.PolicyName, policy =>
            {
                policy.AddAuthenticationSchemes(
                    ServiceApiKeyHandler.SchemeName,
                    JwtBearerDefaults.AuthenticationScheme);
                policy.AddRequirements(new NotificationInternalServiceRequirement());
            });
        });

        context.Services.AddTransient<IAuthorizationHandler, NotificationInternalServiceHandler>();
    }

    private void ConfigureVirtualFileSystem()
    {
        Configure<AbpVirtualFileSystemOptions>(options =>
        {
            options.FileSets.AddEmbedded<CMIBillsNotificationModule>();
        });
    }

    private void ConfigureCors(ServiceConfigurationContext context, IConfiguration configuration)
    {
        var corsOrigins = configuration["App:CorsOrigins"];
        context.Services.AddCors(options =>
        {
            options.AddDefaultPolicy(builder =>
            {
                if (corsOrigins != null)
                {
                    builder
                        .WithOrigins(
                            corsOrigins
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
                    {"Notification", "Notification Service API"}
                },
                options =>
                {
                    options.SwaggerDoc("v1", new OpenApiInfo {Title = "Notification API", Version = "v1"});
                    options.DocInclusionPredicate((_, _) => true);
                    options.CustomSchemaIds(type => type.FullName);
                });
        }
    }

    //private void ConfigureDatabase(ServiceConfigurationContext context)
    //{
    //    Configure<AbpDbConnectionOptions>(options =>
    //    {
    //        options.Databases.Configure("AdministrationService", database =>
    //        {
    //            database.MappedConnections.Add(AbpPermissionManagementDbProperties.ConnectionStringName);
    //            database.MappedConnections.Add(AbpFeatureManagementDbProperties.ConnectionStringName);
    //            database.MappedConnections.Add(AbpSettingManagementDbProperties.ConnectionStringName);
    //        });

    //        options.Databases.Configure("AuditLoggingService", database =>
    //        {
    //            database.MappedConnections.Add(AbpAuditLoggingDbProperties.ConnectionStringName);
    //        });

    //        options.Databases.Configure("SaasService", database =>
    //        {
    //            database.MappedConnections.Add(SaasDbProperties.ConnectionStringName);
    //        });

    //        options.Databases.Configure("LanguageService", database =>
    //        {
    //            database.MappedConnections.Add(LanguageManagementDbProperties.ConnectionStringName);
    //        });
    //    });

    //    context.Services.AddAbpDbContext<NotificationDbContext>(options =>
    //    {
    //        options.AddDefaultRepositories(includeAllEntities: true);
    //    });

    //    Configure<AbpDbContextOptions>(options =>
    //    {
    //        options.Configure(opts =>
    //        {
    //            /* Sets default DBMS for this service */
    //            opts.UseNpgsql();
    //        });

    //        options.Configure<NotificationDbContext>(c =>
    //        {
    //            c.UseNpgsql(b =>
    //            {
    //                b.MigrationsHistoryTable("__Notification_Migrations");
    //            });
    //        });
    //    });
    //}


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
        var connString = configuration.GetConnectionString("Notification");
        if (string.IsNullOrWhiteSpace(connString))
            throw new InvalidOperationException("PostgreSQL connection string is not configured.");

        // 1?? Map ABP module connections
        Configure<AbpDbConnectionOptions>(options =>
        {
            options.Databases.Configure("AdministrationService", db =>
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

        // 2?? Register DbContext & repositories
        context.Services.AddAbpDbContext<NotificationDbContext>(options =>
        {
            options.AddDefaultRepositories(includeAllEntities: true);
        });

        // 3?? Configure EF Core provider
        Configure<AbpDbContextOptions>(options =>
        {
            options.Configure(opts =>
            {
                /* Sets default DBMS for this service */
                opts.UseNpgsql();
            });

            options.Configure<NotificationDbContext>(c =>
            {
                c.UseNpgsql(b =>
                {
                    b.MigrationsHistoryTable("__Notification_Migrations");
                });
            });
        });
    }

    private void ConfigureOracleDatabase(ServiceConfigurationContext context, IConfiguration configuration)
    {
        var connString = configuration.GetConnectionString("Or_Notification");
        if (string.IsNullOrWhiteSpace(connString))
            throw new InvalidOperationException("Oracle connection string is not configured.");

        // 1?? Determine Oracle version & compatibility
        var oracleVersion = configuration.GetValue<int?>("Database:Oracle:Version") ?? 21;
        var compatibility = oracleVersion switch
        {
            23 => OracleSQLCompatibility.DatabaseVersion23,
            21 => OracleSQLCompatibility.DatabaseVersion21,
            19 => OracleSQLCompatibility.DatabaseVersion19,
            _ => OracleSQLCompatibility.DatabaseVersion21
        };

        // 2?? Map ABP module connections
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

        // 3?? Register DbContext & repositories
        context.Services.AddAbpDbContext<NotificationDbContext>(options =>
        {
            options.AddDefaultRepositories(includeAllEntities: true);
        });

        // 4?? Configure EF provider
        Configure<AbpDbContextOptions>(options =>
        {
            options.Configure(opts =>
            {
                /* Sets default DBMS for this service */
                opts.UseOracle(x => x.UseOracleSQLCompatibility(compatibility));
            });

            options.Configure<NotificationDbContext>(c =>
            {
                c.DbContextOptions.UseOracle(connString, b =>
                {
                    b.MigrationsHistoryTable("__Notification_Migrations");
                    b.UseOracleSQLCompatibility(compatibility);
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
                config.UseDbContext<NotificationDbContext>();
            });

            options.Outboxes.Configure(config =>
            {
                config.UseDbContext<NotificationDbContext>();
            });
        });
    }
    
    private void ConfigureIntegrationServices()
    {
        Configure<AbpAspNetCoreMvcOptions>(options =>
        {
            options.ExposeIntegrationServices = false; // F-46: don't auto-expose integration services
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
    
    private void ConfigureObjectMapper(ServiceConfigurationContext context)
    {
        context.Services.AddAutoMapperObjectMapper<CMIBillsNotificationModule>();

        Configure<AbpAutoMapperOptions>(options =>
        {
            options.AddMaps<CMIBillsNotificationModule>(validate: true);
        });
    }
    
    private void ConfigureAutoControllers()
    {
        Configure<AbpAspNetCoreMvcOptions>(options =>
        {
            options
                .ConventionalControllers
                .Create(typeof(CMIBillsNotificationModule).Assembly, opts =>
                {
                    opts.RemoteServiceName = NotificationRemoteServiceConsts.RemoteServiceName;
                    opts.RootPath = NotificationRemoteServiceConsts.ModuleName;
                });
        });
    }
    
    private static void ConfigureSwaggerUI(SwaggerUIOptions options, IConfiguration configuration)
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Notification API");
        options.OAuthClientId(configuration["AuthServer:SwaggerClientId"]);
        options.OAuthScopes("Notification");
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

    private void ConfigureGrpcServer(ServiceConfigurationContext context)
    {
        context.Services.AddGrpc(options =>
        {
            options.EnableDetailedErrors = true;
            options.Interceptors.Add<GrpcExceptionHandlerInterceptor>();
            options.Interceptors.Add<GrpcCorrelationIdServerInterceptor>();
        });
    }

    //private void ConfigureGrpcClients(ServiceConfigurationContext context)
    //{
    //    var configuration = context.Services.GetConfiguration();

    //    context.Services.AddGrpcClient<MerchantConfigPublic.MerchantConfigPublicClient>((services, options) =>
    //    {
    //        //var merchantConfigGrpcUrl = "http://192.168.88.132:7005";
    //        var merchantConfigGrpcUrl = configuration["RemoteServices:MerchantConfigurationService:GrpcUrl"];
    //        options.Address = new Uri(merchantConfigGrpcUrl);

    //    })
    //    .AddInterceptor<GrpcCorrelationIdClientInterceptor>();

    //}
}