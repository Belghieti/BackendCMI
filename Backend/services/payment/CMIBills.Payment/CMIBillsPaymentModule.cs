using CMIBills.Payment.Localization;
using CMIBills.Payment.ExceptionHandling;
using Volo.Abp.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.DependencyInjection;
using System.Linq;
using System;
using System.Net;
using CMIBills.Payment.ActorPaymentModes;
using CMIBills.Payment.PaymentModes;
using CMIBills.Authentication.POS.Authorization;
using CMIBills.MerchantConfiguration;
using CMIBills.Payment.ActorPaymentMethods;
using CMIBills.Payment.Data;
using CMIBills.Payment.Entities.Reconciliations;
using CMIBills.Payment.Entities.Refunds;
using CMIBills.Payment.Grpc.Interceptors;
using CMIBills.Payment.HealthChecks;
using CMIBills.Payment.Helpers;
using CMIBills.Payment.PaymentMethods;
using CMIBills.Payment.Payments;
using CMIBills.Payment.Receipts;
using CMIBills.Payment.Refunds;
using CMIBills.Payment.SwaggerFilters;
using CMIBills.POSAuthentication;
using CMIBills.Shared.Authorization;
using Medallion.Threading;
using Medallion.Threading.Redis;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using POSAuthClient;
using Prometheus;
using StackExchange.Redis;
using Swashbuckle.AspNetCore.SwaggerUI;
using Volo.Abp;
using Volo.Abp.AspNetCore.ExceptionHandling;
using IExceptionToErrorInfoConverter = Volo.Abp.AspNetCore.ExceptionHandling.IExceptionToErrorInfoConverter;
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
using Volo.Abp.Localization;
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
using Volo.Abp.Validation.Localization;
using Volo.Abp.VirtualFileSystem;
using Volo.Saas;
using Volo.Saas.EntityFrameworkCore;

namespace CMIBills.Payment;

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
    typeof(CMIBillsPaymentContractsModule),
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
    typeof(AuthorizationModule),
    typeof(CMIBills.Shared.SharedModule)
    )]
public class CMIBillsPaymentModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var configuration = context.Services.GetConfiguration();
        var env = context.Services.GetHostingEnvironment();

        var redis = CreateRedisConnection(configuration);

        ConfigurePII(configuration);
        ConfigureMultiTenancy();
        ConfigureExceptionHttpStatusCodes();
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

        // gRPC clients
        ConfigureGrpcClients(context);
        ConfigureGrpcServer(context);

        // Fatourati per-system key resolver caches encrypted blobs in IMemoryCache.
        context.Services.AddMemoryCache();

        Configure<AbpExceptionHandlingOptions>(options =>
        {
            options.SendExceptionsDetailsToClients = false; // F-19: no internal exception details to clients
            options.SendStackTraceToClients = false;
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
        });
    }

    public override async Task OnPreApplicationInitializationAsync(ApplicationInitializationContext context)
    {
        using var scope = context.ServiceProvider.CreateScope();
        await scope.ServiceProvider
            .GetRequiredService<PaymentRuntimeDatabaseMigrator>()
            .CheckAndApplyDatabaseMigrationsAsync();
    }

    private ConnectionMultiplexer CreateRedisConnection(IConfiguration configuration)
    {
        return ConnectionMultiplexer.Connect(configuration["Redis:Configuration"]);
    }

    private void ConfigureHealthChecks(ServiceConfigurationContext context)
    {
        context.Services.AddPaymentHealthChecks();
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

    /// <summary>
    /// Maps the CMI-facing business error codes onto meaningful HTTP status codes.
    /// </summary>
    /// <remarks>
    /// ABP answers 403 Forbidden for any IBusinessException that has no explicit mapping
    /// (verified against DefaultHttpExceptionStatusCodeFinder in Volo.Abp.AspNetCore 9.2.0).
    /// Unmapped, "transaction not found" would reach CMI as a 403 and send them off debugging
    /// their token for what is a plain 404.
    /// </remarks>
    private void ConfigureExceptionHttpStatusCodes()
    {
        // The table lives in PaymentErrorHttpStatusCodes so the contract can be asserted by the test
        // suite, which stands up the module's SERVICES but not the module class itself. Adding a mapping
        // means editing that table, not this method.
        Configure<AbpExceptionHttpStatusCodeOptions>(options =>
        {
            foreach (var mapping in PaymentErrorHttpStatusCodes.Map)
            {
                options.Map(mapping.Key, mapping.Value);
            }
        });
    }

    private void ConfigureJwtBearer(ServiceConfigurationContext context, IConfiguration configuration)
    {
        context.Services.AddAuthentication(options =>
        {
            // Keep JWT as default
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        })
        .AddAbpJwtBearer(options =>
        {
            options.Authority = configuration["AuthServer:Authority"];
            options.MetadataAddress = configuration["AuthServer:MetaAddress"]!.EnsureEndsWith('/') + ".well-known/openid-configuration";
            options.RequireHttpsMetadata = configuration.GetValue<bool>(configuration["AuthServer:RequireHttpsMetadata"]);
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidAudiences = new[] { "Payment", "CmiPayment" },
                ValidateAudience = false
            };
        });

        // Add authorization policies
        context.Services.AddAuthorization(options =>
        {
            options.AddPolicy("CmiPayment", policy =>
            {
                policy.AddAuthenticationSchemes(JwtBearerDefaults.AuthenticationScheme);
                policy.RequireAuthenticatedUser();
                policy.RequireClaim("scope", "CmiPayment");
            });
        });
    }

    private void ConfigureVirtualFileSystem()
    {
        Configure<AbpVirtualFileSystemOptions>(options =>
        {
            options.FileSets.AddEmbedded<CMIBillsPaymentModule>();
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

    //private void ConfigureSwagger(ServiceConfigurationContext context, IConfiguration configuration)
    //{
    //    if (IsSwaggerEnabled(configuration))
    //    {
    //        context.Services.AddAbpSwaggerGenWithOAuth(
    //            authority: configuration["AuthServer:Authority"],
    //            scopes: new Dictionary<string, string>
    //            {
    //                {"Payment", "Payment Service API"}
    //            },
    //            options =>
    //            {
    //                options.SwaggerDoc("v1", new OpenApiInfo { Title = "Payment API", Version = "v1" });
    //                options.DocInclusionPredicate((_, _) => true);
    //                options.CustomSchemaIds(type => type.FullName);

    //                options.AddSecurityDefinition("POS-Headers", new OpenApiSecurityScheme
    //                {
    //                    Type = SecuritySchemeType.ApiKey,
    //                    In = ParameterLocation.Header,
    //                    Name = "X-Terminal-ID",
    //                    Description = "POS Terminal ID (required header)"
    //                });

    //                options.AddSecurityDefinition("POS-Session", new OpenApiSecurityScheme
    //                {
    //                    Type = SecuritySchemeType.ApiKey,
    //                    In = ParameterLocation.Header,
    //                    Name = "X-Session-Token",
    //                    Description = "POS Session Token (required header)"
    //                });
    //                //// Add operation filter to handle POS authorization requirements
    //                options.OperationFilter<POSAuthOperationFilter>();

    //            });

    //    }
    //}

    private void ConfigureSwagger(ServiceConfigurationContext context, IConfiguration configuration)
    {
        if (IsSwaggerEnabled(configuration))
        {
            context.Services.AddAbpSwaggerGenWithOAuth(
                authority: configuration["AuthServer:Authority"],
                scopes: new Dictionary<string, string>
                {
                {"Payment", "Payment Service API"},
                {"CmiPayment", "CMI Payment Scope"} // Add your scope here
                },
            options =>
                {
                    options.SwaggerDoc("v1", new OpenApiInfo { Title = "Payment API", Version = "v1" });
                    options.DocInclusionPredicate((_, _) => true);
                    options.CustomSchemaIds(type => type.FullName);

                    //options.ConfigureForSystemTextJson();
                    options.UseInlineDefinitionsForEnums();

                    // Manual Bearer Token input (alternative to OAuth2)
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
                    options.OperationFilter<BearerAuthOperationFilter>();
                    // Add operation filter to handle POS authorization requirements
                    options.OperationFilter<POSAuthOperationFilter>();
                    // Add operation filter to handle Bearer token authorization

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

    //    context.Services.AddAbpDbContext<PaymentDbContext>(options =>
    //    {
    //        options.AddDefaultRepositories();
    //        options.AddRepository<PaymentMethod, PaymentMethods.EfCorePaymentMethodRepository>();

    //        options.AddRepository<Receipt, Receipts.EfCoreReceiptRepository>();

    //        options.AddRepository<CMIBills.Payment.Payments.Payment, Payments.EfCorePaymentRepository>();

    //        options.AddRepository<ActorPaymentMethod, ActorPaymentMethods.EfCoreActorPaymentMethodRepository>();

    //        options.AddRepository<Refund, Refunds.EfCoreRefundRepository>();

    //   options.AddRepository<PaymentMode, PaymentModes.EfCorePaymentModeRepository>();

    //    options.AddRepository<ActorPaymentMode, ActorPaymentModes.EfCoreActorPaymentModeRepository>();

    ///});

    //    Configure<AbpDbContextOptions>(options =>
    //    {
    //        options.Configure(opts =>
    //        {
    //            /* Sets default DBMS for this service */
    //            opts.UseNpgsql();
    //        });

    //        options.Configure<PaymentDbContext>(c =>
    //        {
    //            c.UseNpgsql(b =>
    //            {
    //                b.MigrationsHistoryTable("__Payment_Migrations");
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
        var connString = configuration.GetConnectionString("Payment");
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
        context.Services.AddAbpDbContext<PaymentDbContext>(options =>
        {
            options.AddDefaultRepositories();
            options.AddRepository<PaymentMethod, PaymentMethods.EfCorePaymentMethodRepository>();
            options.AddRepository<Receipt, Receipts.EfCoreReceiptRepository>();
            options.AddRepository<CMIBills.Payment.Payments.Payment, Payments.EfCorePaymentRepository>();
            options.AddRepository<ActorPaymentMethod, ActorPaymentMethods.EfCoreActorPaymentMethodRepository>();
            options.AddRepository<Refund, Refunds.EfCoreRefundRepository>();
            options.AddRepository<PaymentMode, PaymentModes.EfCorePaymentModeRepository>();
            options.AddRepository<ActorPaymentMode, ActorPaymentModes.EfCoreActorPaymentModeRepository>();
            options.AddRepository<ReconciliationBatch, Data.Reconciliations.EfCoreReconciliationBatchRepository>();
            options.AddRepository<ReconciliationItem, Data.Reconciliations.EfCoreReconciliationItemRepository>();
        });

        // 3?? Configure EF Core provider
        Configure<AbpDbContextOptions>(options =>
        {
            options.Configure(opts =>
            {
                opts.UseNpgsql();
            });

            options.Configure<PaymentDbContext>(c =>
            {
                c.UseNpgsql(b =>
                {
                    b.MigrationsHistoryTable("__Payment_Migrations");
                });
            });
        });
    }

    private void ConfigureOracleDatabase(ServiceConfigurationContext context, IConfiguration configuration)
    {
        var connString = configuration.GetConnectionString("Or_Payment");
        if (string.IsNullOrWhiteSpace(connString))
            throw new InvalidOperationException("Oracle connection string is not configured.");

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
        context.Services.AddAbpDbContext<PaymentDbContext>(options =>
        {
            options.AddDefaultRepositories();
            options.AddRepository<PaymentMethod, PaymentMethods.EfCorePaymentMethodRepository>();
            options.AddRepository<Receipt, Receipts.EfCoreReceiptRepository>();
            options.AddRepository<CMIBills.Payment.Payments.Payment, Payments.EfCorePaymentRepository>();
            options.AddRepository<ActorPaymentMethod, ActorPaymentMethods.EfCoreActorPaymentMethodRepository>();
            options.AddRepository<Refund, Refunds.EfCoreRefundRepository>();
            options.AddRepository<PaymentMode, PaymentModes.EfCorePaymentModeRepository>();
            options.AddRepository<ActorPaymentMode, ActorPaymentModes.EfCoreActorPaymentModeRepository>();
            options.AddRepository<ReconciliationBatch, Data.Reconciliations.EfCoreReconciliationBatchRepository>();
            options.AddRepository<ReconciliationItem, Data.Reconciliations.EfCoreReconciliationItemRepository>();
        });

        // 3?? Configure EF provider for Oracle
        Configure<AbpDbContextOptions>(options =>
        {
            options.Configure(opts =>
            {
                opts.UseOracle(x => x.UseOracleSQLCompatibility(compatibility));
            });

            options.Configure<PaymentDbContext>(c =>
            {
                c.DbContextOptions.UseOracle(connString, b =>
                {
                    b.MigrationsHistoryTable("__Payment_Migrations");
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
                config.UseDbContext<PaymentDbContext>();
            });

            options.Outboxes.Configure(config =>
            {
                config.UseDbContext<PaymentDbContext>();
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
        context.Services.AddAutoMapperObjectMapper<CMIBillsPaymentModule>();

        Configure<AbpAutoMapperOptions>(options =>
        {
            options.AddMaps<CMIBillsPaymentModule>(validate: true);
        });
    }

    private void ConfigureAutoControllers()
    {
        Configure<AbpAspNetCoreMvcOptions>(options =>
        {
            options
                .ConventionalControllers
                .Create(typeof(CMIBillsPaymentModule).Assembly, opts =>
                {
                    opts.RemoteServiceName = PaymentRemoteServiceConsts.RemoteServiceName;
                    opts.RootPath = PaymentRemoteServiceConsts.ModuleName;
                });
        });
    }

    private static void ConfigureSwaggerUI(SwaggerUIOptions options, IConfiguration configuration)
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Payment API");
        options.OAuthClientId(configuration["AuthServer:SwaggerClientId"]);
        options.OAuthScopes("Payment", "CmiPayment");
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
        // MerchantConfig client
        context.Services.AddGrpcClient<MerchantConfigPublic.MerchantConfigPublicClient>((services, options) =>
        {
            //var merchantConfigGrpcUrl = "http://192.168.88.132:7005";
            var merchantConfigGrpcUrl = configuration["RemoteServices:MerchantConfigurationService:GrpcUrl"];
            options.Address = new Uri(merchantConfigGrpcUrl);
        })
        .AddInterceptor<GrpcCorrelationIdClientInterceptor>();

        // POSAuthentication client
        context.Services.AddGrpcClient<POSAuthenticationPublic.POSAuthenticationPublicClient>((services, options) =>
        {
            //var posAuthGrpcUrl = "http://192.168.88.132:7004";
            var posAuthGrpcUrl = configuration["RemoteServices:POSAuthenticationService:GrpcUrl"];
            options.Address = new Uri(posAuthGrpcUrl);
        })
        .AddInterceptor<GrpcCorrelationIdClientInterceptor>();
    }


    public override void PostConfigureServices(ServiceConfigurationContext context)
    {
        // F-19 turned client-facing detail off, which is right, but it left every PAYMENT_* code
        // rendering "An internal error occurred during your request!" - see
        // PaymentErrorMessageLocalizer for why ABP's localization never fires on these codes, and
        // why renaming 58 wire contracts is the wrong way to fix a message.
        //
        // This must be POST-configure: ABP registers its own converter from a dependency module by
        // convention, and in ConfigureServices the descriptor is not reliably there yet to wrap.
        DecorateExceptionConverter(context.Services);
    }

    /// <summary>
    /// Wraps whatever <see cref="IExceptionToErrorInfoConverter"/> is registered with
    /// <see cref="PaymentErrorMessageLocalizer"/>, preserving the original's lifetime and the way it
    /// was registered (type, factory or instance).
    ///
    /// <para>
    /// Done by hand because the solution does not reference Scrutor, and done HERE - at the end of
    /// ConfigureServices - because the descriptor being wrapped is registered by a dependency module,
    /// which is configured before this one. If no converter is registered the method does nothing
    /// rather than inventing one: that would mean ABP changed shape, and failing loudly at startup
    /// over an error MESSAGE would be a poor trade.
    /// </para>
    /// </summary>
    private static void DecorateExceptionConverter(IServiceCollection services)
    {
        var original = services.LastOrDefault(d => d.ServiceType == typeof(IExceptionToErrorInfoConverter));
        if (original == null || original.ImplementationType == typeof(PaymentErrorMessageLocalizer))
        {
            return;
        }

        services.Remove(original);

        services.Add(ServiceDescriptor.Describe(
            typeof(IExceptionToErrorInfoConverter),
            sp => new PaymentErrorMessageLocalizer(
                (IExceptionToErrorInfoConverter)Materialize(sp, original),
                sp.GetRequiredService<IStringLocalizer<PaymentResource>>(),
                sp.GetService<ILogger<PaymentErrorMessageLocalizer>>()),
            original.Lifetime));
    }

    private static object Materialize(IServiceProvider sp, ServiceDescriptor descriptor)
    {
        if (descriptor.ImplementationInstance != null)
        {
            return descriptor.ImplementationInstance;
        }

        if (descriptor.ImplementationFactory != null)
        {
            return descriptor.ImplementationFactory(sp);
        }

        return ActivatorUtilities.CreateInstance(sp, descriptor.ImplementationType!);
    }
}