using CMIBills.MerchantConfiguration.UserActorAssignments;
using CMIBills.Authentication.POS.Authorization;
using CMIBills.MerchantConfiguration.ActorPaymentMethods;
using CMIBills.MerchantConfiguration.ActorRelations;
using CMIBills.MerchantConfiguration.ActorRelationTypes;
using CMIBills.MerchantConfiguration.Actors;
using CMIBills.MerchantConfiguration.ActorTypes;
using CMIBills.MerchantConfiguration.Billers;
using CMIBills.MerchantConfiguration.FatouratiSystemKeys;
using CMIBills.MerchantConfiguration.BillGroups;
using CMIBills.MerchantConfiguration.Bills;
using CMIBills.MerchantConfiguration.Data;
using CMIBills.MerchantConfiguration.FormLines;
using CMIBills.MerchantConfiguration.Forms;
using CMIBills.MerchantConfiguration.Grpc.Interceptors;
using CMIBills.MerchantConfiguration.Grpc.OutBound.Services;
using CMIBills.MerchantConfiguration.HealthChecks;
using CMIBills.MerchantConfiguration.Helpers;
using CMIBills.MerchantConfiguration.HttpCommunications.Fatourati.Bills;
using CMIBills.MerchantConfiguration.MenuLines;
using CMIBills.MerchantConfiguration.OperatorBillers;
using CMIBills.MerchantConfiguration.Operators;
using CMIBills.MerchantConfiguration.OperatorTypes;
using CMIBills.MerchantConfiguration.PdvTypes;
using CMIBills.MerchantConfiguration.PointsOfServices;
using CMIBills.MerchantConfiguration.Services.Fatourati;
using CMIBills.MerchantConfiguration.TerminalBrands;
using CMIBills.MerchantConfiguration.TerminalCapacities;
using CMIBills.MerchantConfiguration.TerminalModels;
using CMIBills.MerchantConfiguration.TerminalOperatingSystems;
using CMIBills.MerchantConfiguration.TerminalStatuses;
using CMIBills.MerchantConfiguration.TerminalTypes;
using CMIBills.MerchantConfiguration.TpeConfiguration;
using CMIBills.POSAuthentication;
using Medallion.Threading;
using Medallion.Threading.Redis;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.OpenApi.Models;
using POSAuthClient;
using Prometheus;
using StackExchange.Redis;
using Swashbuckle.AspNetCore.SwaggerUI;
using System.Text;
using Volo.Abp;
using Volo.Abp.AspNetCore.ExceptionHandling;
using Volo.Abp.AspNetCore.MultiTenancy;
using Volo.Abp.AspNetCore.Mvc;
using Volo.Abp.AspNetCore.Mvc.AntiForgery;
using Volo.Abp.AspNetCore.Mvc.Response;
using Volo.Abp.AspNetCore.Mvc.UI.MultiTenancy;
using Volo.Abp.AspNetCore.Serilog;
using Volo.Abp.Auditing;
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
using Volo.Abp.Json.SystemTextJson;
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

namespace CMIBills.MerchantConfiguration;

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
    typeof(CMIBillsMerchantConfigurationContractsModule),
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
    typeof(AbpHttpClientModule),
    typeof(POSAuthClientModule),
    typeof(CMIBills.Shared.SharedModule)
    )]
public class CMIBillsMerchantConfigurationModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var configuration = context.Services.GetConfiguration();
        var env = context.Services.GetHostingEnvironment();

        var redis = CreateRedisConnection(configuration);
        //context.Services.AddAlwaysAllowAuthorization();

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
        ConfigureIntegrationServices();
        ConfigureAntiForgery(env);
        ConfigureVirtualFileSystem();
        ConfigureObjectMapper(context);
        ConfigureAutoControllers();
        ConfigureDynamicClaims(context);
        ConfigureHealthChecks(context);

        context.Services.TransformAbpClaims();

        Configure<AbpExceptionHandlingOptions>(options =>
        {
            options.SendExceptionsDetailsToClients = false; // F-19: no internal exception details to clients
            options.SendStackTraceToClients = false;
        });

        Configure<AbpExceptionHttpStatusCodeOptions>(
            CMIBills.MerchantConfiguration.Services.Authorization.MerchantConfigurationHttpStatusCodes.Apply);

        context.Services.PostConfigure<MvcOptions>(options =>
        {
            var toRemove = options.Filters
                .OfType<ServiceFilterAttribute>()
                .FirstOrDefault(f => f.ServiceType == typeof(AbpNoContentActionFilter));

            if (toRemove != null)
            {
                options.Filters.Remove(toRemove);
            }
        });

        context.Services.AddTransient<IFatouratiGetBillsService, FatouratiGetBillsService>();

        // 🔹 Register cached terminal configuration service (ABP distributed cache via Redis)
        context.Services.AddScoped<CachedTerminalConfigurationService>();

        // Fatourati per-system key resolver uses IMemoryCache for the encrypted blob.
        context.Services.AddMemoryCache();

        ConfigureGrpcServer(context);
        ConfigureGrpcClients(context);

        Configure<AbpAuditingOptions>(options =>
        {
            // Ignore Stream and related types from auditing
            options.IgnoredTypes.Add(typeof(Stream));
            options.IgnoredTypes.Add(typeof(StreamReader));
            options.IgnoredTypes.Add(typeof(StreamWriter));
            options.IgnoredTypes.Add(typeof(Encoding));
        });

        // Configure JSON serializer to ignore problematic types
        Configure<AbpSystemTextJsonSerializerOptions>(options =>
        {
            options.JsonSerializerOptions.Converters.Add(new EncodingConverter());
        });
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
        //app.UseAbpStudioLink();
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
            endpoints.MapGrpcService<MerchantConfigGrpcService>();
        });
    }

    public override async Task OnPreApplicationInitializationAsync(ApplicationInitializationContext context)
    {
        using var scope = context.ServiceProvider.CreateScope();
        await scope.ServiceProvider
            .GetRequiredService<MerchantConfigurationRuntimeDatabaseMigrator>()
            .CheckAndApplyDatabaseMigrationsAsync();
    }

    private ConnectionMultiplexer CreateRedisConnection(IConfiguration configuration)
    {
        return ConnectionMultiplexer.Connect(configuration["Redis:Configuration"]);
    }

    private void ConfigureHealthChecks(ServiceConfigurationContext context)
    {
        context.Services.AddMerchantConfigurationHealthChecks();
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

    private void ConfigureVirtualFileSystem()
    {
        Configure<AbpVirtualFileSystemOptions>(options =>
        {
            options.FileSets.AddEmbedded<CMIBillsMerchantConfigurationModule>();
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
                    {"MerchantConfiguration", "MerchantConfiguration Service API"}
                },
                options =>
                {
                    options.SwaggerDoc("v1", new OpenApiInfo { Title = "MerchantConfiguration API", Version = "v1" });
                    options.DocInclusionPredicate((_, _) => true);
                    options.CustomSchemaIds(type => type.FullName);

                    // Bearer token input for DualAuth endpoints
                    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                    {
                        Type = SecuritySchemeType.Http,
                        Scheme = "bearer",
                        BearerFormat = "JWT",
                        In = ParameterLocation.Header,
                        Name = "Authorization",
                        Description = "Enter your JWT token (without 'Bearer ' prefix)"
                    });

                    // Keep your existing POS authentication definitions
                    options.AddSecurityDefinition("POS-Headers", new OpenApiSecurityScheme
                    {
                        Type = SecuritySchemeType.ApiKey,
                        In = ParameterLocation.Header,
                        Name = "X-Terminal-ID",
                        Description = "POS Terminal ID (required header)"
                    });

                    options.AddSecurityDefinition("POS-Session", new OpenApiSecurityScheme
                    {
                        Type = SecuritySchemeType.ApiKey,
                        In = ParameterLocation.Header,
                        Name = "X-Session-Token",
                        Description = "POS Session Token (required header)"
                    });
                    // Add operation filter to handle POS authorization requirements
                    options.OperationFilter<POSAuthOperationFilter>();
                });
        }
    }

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
        var connString = configuration.GetConnectionString("MerchantConfiguration");
        if (string.IsNullOrWhiteSpace(connString))
            throw new InvalidOperationException("PostgreSQL connection string 'MerchantConfiguration' is not configured.");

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
        context.Services.AddAbpDbContext<MerchantConfigurationDbContext>(options =>
        {
            options.AddDefaultRepositories();
            options.AddRepository<ActorType, ActorTypes.EfCoreActorTypeRepository>();
            options.AddRepository<OperatorType, OperatorTypes.EfCoreOperatorTypeRepository>();
            options.AddRepository<PdvType, PdvTypes.EfCorePdvTypeRepository>();
            options.AddRepository<TerminalStatus, TerminalStatuses.EfCoreTerminalStatusRepository>();
            options.AddRepository<Actor, Actors.EfCoreActorRepository>();
            options.AddRepository<Biller, Billers.EfCoreBillerRepository>();
            options.AddRepository<Operator, Operators.EfCoreOperatorRepository>();
            options.AddRepository<PointsOfService, PointsOfServices.EfCorePointsOfServiceRepository>();
            options.AddRepository<TerminalBrand, TerminalBrands.EfCoreTerminalBrandRepository>();
            options.AddRepository<TerminalModel, TerminalModels.EfCoreTerminalModelRepository>();
            options.AddRepository<TerminalOperatingSystem, TerminalOperatingSystems.EfCoreTerminalOperatingSystemRepository>();
            options.AddRepository<TerminalType, TerminalTypes.EfCoreTerminalTypeRepository>();
            options.AddRepository<TerminalCapacity, TerminalCapacities.EfCoreTerminalCapacityRepository>();
            options.AddRepository<OperatorBiller, OperatorBillers.EfCoreOperatorBillerRepository>();
            options.AddRepository<ActorPaymentMethod, ActorPaymentMethods.EfCoreActorPaymentMethodRepository>();
            options.AddRepository<ActorRelationType, ActorRelationTypes.EfCoreActorRelationTypeRepository>();
            options.AddRepository<ActorRelation, ActorRelations.EfCoreActorRelationRepository>();
            options.AddRepository<Bill, Bills.EfCoreBillRepository>();
            options.AddRepository<BillGroup, BillGroups.EfCoreBillGroupRepository>();
            options.AddRepository<Form, Forms.EfCoreFormRepository>();
            options.AddRepository<FormLine, FormLines.EfCoreFormLineRepository>();
            options.AddRepository<MenuLine, MenuLines.EfCoreMenuLineRepository>();
            options.AddRepository<CMIBills.MerchantConfiguration.ActorMenuLines.ActorMenuLine, CMIBills.MerchantConfiguration.ActorMenuLines.EfCoreActorMenuLineRepository>();
            options.AddRepository<UserActorAssignment, UserActorAssignments.EfCoreUserActorAssignmentRepository>();
            options.AddRepository<FatouratiSystemKey, FatouratiSystemKeys.EfCoreFatouratiSystemKeyRepository>();

        });

        Configure<AbpDbContextOptions>(options =>
            {
                options.Configure(opts =>
                {
                    /* Sets default DBMS for this service */
                    opts.UseNpgsql();
                });

                options.Configure<MerchantConfigurationDbContext>(c =>
                {
                    c.UseNpgsql(b =>
                    {
                        b.MigrationsHistoryTable("__MerchantConfiguration_Migrations");
                    });
                });
            });

    }

    private void ConfigureOracleDatabase(ServiceConfigurationContext context, IConfiguration configuration)
    {
        var connString = configuration.GetConnectionString("Or_MerchantConfiguration");
        if (string.IsNullOrWhiteSpace(connString))
            throw new InvalidOperationException("Oracle connection string 'Or_MerchantConfiguration' is not configured.");

        // Read Oracle version from configuration, fallback to 21
        var oracleVersion = configuration.GetValue<int?>("Database:Oracle:Version") ?? 21;
        var compatibility = oracleVersion switch
        {
            23 => OracleSQLCompatibility.DatabaseVersion23,
            21 => OracleSQLCompatibility.DatabaseVersion21,
            19 => OracleSQLCompatibility.DatabaseVersion19,
            _ => OracleSQLCompatibility.DatabaseVersion21
        };

        // 1?? Map ABP module connections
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

        // 2?? Register DbContext & repositories
        context.Services.AddAbpDbContext<MerchantConfigurationDbContext>(options =>
        {
            options.AddDefaultRepositories();
            options.AddRepository<ActorType, ActorTypes.EfCoreActorTypeRepository>();
            options.AddRepository<OperatorType, OperatorTypes.EfCoreOperatorTypeRepository>();
            options.AddRepository<PdvType, PdvTypes.EfCorePdvTypeRepository>();
            options.AddRepository<TerminalStatus, TerminalStatuses.EfCoreTerminalStatusRepository>();
            options.AddRepository<Actor, Actors.EfCoreActorRepository>();
            options.AddRepository<Biller, Billers.EfCoreBillerRepository>();
            options.AddRepository<Operator, Operators.EfCoreOperatorRepository>();
            options.AddRepository<PointsOfService, PointsOfServices.EfCorePointsOfServiceRepository>();
            options.AddRepository<TerminalBrand, TerminalBrands.EfCoreTerminalBrandRepository>();
            options.AddRepository<TerminalModel, TerminalModels.EfCoreTerminalModelRepository>();
            options.AddRepository<TerminalOperatingSystem, TerminalOperatingSystems.EfCoreTerminalOperatingSystemRepository>();
            options.AddRepository<TerminalType, TerminalTypes.EfCoreTerminalTypeRepository>();
            options.AddRepository<TerminalCapacity, TerminalCapacities.EfCoreTerminalCapacityRepository>();
            options.AddRepository<OperatorBiller, OperatorBillers.EfCoreOperatorBillerRepository>();
            options.AddRepository<ActorPaymentMethod, ActorPaymentMethods.EfCoreActorPaymentMethodRepository>();
            options.AddRepository<ActorRelationType, ActorRelationTypes.EfCoreActorRelationTypeRepository>();
            options.AddRepository<ActorRelation, ActorRelations.EfCoreActorRelationRepository>();
            options.AddRepository<Bill, Bills.EfCoreBillRepository>();
            options.AddRepository<BillGroup, BillGroups.EfCoreBillGroupRepository>();
            options.AddRepository<Form, Forms.EfCoreFormRepository>();
            options.AddRepository<FormLine, FormLines.EfCoreFormLineRepository>();
            options.AddRepository<MenuLine, MenuLines.EfCoreMenuLineRepository>();
            options.AddRepository<CMIBills.MerchantConfiguration.ActorMenuLines.ActorMenuLine, CMIBills.MerchantConfiguration.ActorMenuLines.EfCoreActorMenuLineRepository>();
            options.AddRepository<FatouratiSystemKey, FatouratiSystemKeys.EfCoreFatouratiSystemKeyRepository>();
        });

        // 3?? Configure EF provider for this DbContext
        Configure<AbpDbContextOptions>(options =>
        {
            options.Configure(opts =>
            {
                /* Sets default DBMS for this service */
                opts.UseOracle(x => x.UseOracleSQLCompatibility(compatibility));
            });

            options.Configure<MerchantConfigurationDbContext>(c =>
            {
                c.DbContextOptions.UseOracle(connString, b =>
                {
                    b.MigrationsHistoryTable("__MerchantConfiguration_Migrations");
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
                config.UseDbContext<MerchantConfigurationDbContext>();
            });

            options.Outboxes.Configure(config =>
            {
                config.UseDbContext<MerchantConfigurationDbContext>();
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
                //options.AutoValidateIgnoredHttpMethods.Remove("POST");
            });
        }
    }

    private void ConfigureObjectMapper(ServiceConfigurationContext context)
    {
        context.Services.AddAutoMapperObjectMapper<CMIBillsMerchantConfigurationModule>();

        Configure<AbpAutoMapperOptions>(options =>
        {
            options.AddMaps<CMIBillsMerchantConfigurationModule>(validate: true);
        });
    }

    private void ConfigureAutoControllers()
    {
        Configure<AbpAspNetCoreMvcOptions>(options =>
        {
            options
                .ConventionalControllers
                .Create(typeof(CMIBillsMerchantConfigurationModule).Assembly, opts =>
                {
                    opts.RemoteServiceName = MerchantConfigurationRemoteServiceConsts.RemoteServiceName;
                    opts.RootPath = MerchantConfigurationRemoteServiceConsts.ModuleName;
                });
        });
    }

    private static void ConfigureSwaggerUI(SwaggerUIOptions options, IConfiguration configuration)
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "MerchantConfiguration API");
        options.OAuthClientId(configuration["AuthServer:SwaggerClientId"]);
        options.OAuthScopes("MerchantConfiguration");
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

    private void ConfigureGrpcClients(ServiceConfigurationContext context)
    {
        var configuration = context.Services.GetConfiguration();
        // POSAuthentication client
        context.Services.AddGrpcClient<POSAuthenticationPublic.POSAuthenticationPublicClient>((services, options) =>
        {
            //var posAuthGrpcUrl = "http://192.168.88.132:7004";
            var posAuthGrpcUrl = configuration["RemoteServices:POSAuthenticationService:GrpcUrl"];
            options.Address = new Uri(posAuthGrpcUrl);
        })
        .AddInterceptor<GrpcCorrelationIdClientInterceptor>(); ;
    }

}