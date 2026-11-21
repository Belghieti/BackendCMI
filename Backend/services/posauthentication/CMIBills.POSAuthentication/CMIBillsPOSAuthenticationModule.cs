using CMIBills.MerchantConfiguration;
using CMIBills.Notification.Grpc;
using CMIBills.POSAuthentication.AuthChallenges;
using CMIBills.POSAuthentication.Authentication;
using CMIBills.POSAuthentication.Data;
using CMIBills.POSAuthentication.Grpc.Interceptors;
using CMIBills.POSAuthentication.HealthChecks;
using CMIBills.POSAuthentication.Services.Dtos.Authentication;
using CMIBills.POSAuthentication.Terminals;
using Medallion.Threading;
using Medallion.Threading.Redis;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using System.Threading.RateLimiting;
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

namespace CMIBills.POSAuthentication;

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
    typeof(CMIBillsPOSAuthenticationContractsModule),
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
public class CMIBillsPOSAuthenticationModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var configuration = context.Services.GetConfiguration();
        var env = context.Services.GetHostingEnvironment();
        Configure<SessionTokenOptions>(configuration.GetSection("SessionToken"));
        Configure<HardwareImprintOptions>(configuration.GetSection("HardwareImprint"));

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
        ConfigureGrpcServer(context);
        ConfigureGrpcClients(context);
        ConfigureRateLimiting(context);
        ConfigureExceptionHttpStatusCodes();

        // D5. SoftPosLoginService keys its aggregate failed-attempt counter on the source address, the
        // same way ConfigureRateLimiting partitions the endpoint's request limiter. TryAdd-based and
        // idempotent, declared here so the dependency is explicit rather than inherited by luck from
        // whichever ABP module happens to need it.
        context.Services.AddHttpContextAccessor();

        // D5. Whether that aggregate counter REFUSES a login or only reports the burst. Defaults to
        // report-only because RemoteIpAddress is the gateway's address behind the current ingress -
        // read SoftPosLoginLockoutOptions before turning it on.
        Configure<SoftPosLoginLockoutOptions>(configuration.GetSection("SoftPosLoginLockout"));
    }

    /// <summary>
    /// The status each business code answers with. Without this, every one of them answered ABP's
    /// default 403, which on the key endpoints reads as "you are not allowed" when it means "that is
    /// not the key on file". The table lives in
    /// <see cref="POSAuthenticationErrorHttpStatusCodes"/> so the suite can assert the contract
    /// without standing the module up; adding a mapping means editing that table, not this method.
    /// </summary>
    private void ConfigureExceptionHttpStatusCodes()
    {
        Configure<AbpExceptionHttpStatusCodeOptions>(options =>
        {
            foreach (var mapping in POSAuthenticationErrorHttpStatusCodes.Map)
            {
                options.Map(mapping.Key, mapping.Value);
            }
        });
    }

    private void ConfigureRateLimiting(ServiceConfigurationContext context)
    {
        context.Services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            // Per-source-IP fixed window for the anonymous SoftPOS login endpoint. The per-terminal
            // failed-attempt lockout (SoftPosLoginService) is the primary brute-force defense; this
            // caps raw request volume from a single origin.
            options.AddPolicy(POSAuthenticationRateLimitingConsts.SoftPosLoginPolicy, httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 10,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0
                    }));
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
        app.UseRateLimiter();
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
            endpoints.MapGrpcService<CMIBills.POSAuthentication.Grpc.OutBound.Services.POSAuthenticationGrpcService>();
        });
    }

    public override async Task OnPreApplicationInitializationAsync(ApplicationInitializationContext context)
    {
        using var scope = context.ServiceProvider.CreateScope();
        await scope.ServiceProvider
            .GetRequiredService<POSAuthenticationRuntimeDatabaseMigrator>()
            .CheckAndApplyDatabaseMigrationsAsync();
    }

    private ConnectionMultiplexer CreateRedisConnection(IConfiguration configuration)
    {
        return ConnectionMultiplexer.Connect(configuration["Redis:Configuration"]);
    }

    private void ConfigureHealthChecks(ServiceConfigurationContext context)
    {
        context.Services.AddPOSAuthenticationHealthChecks();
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

        // IDX10609 noise fix: terminals present their POS *session* token as "Authorization: Bearer <JWE>"
        // on the anonymous validate-session endpoint. That token is a nested JWE (5 segments / 4 dots),
        // encrypted with a POSAuth-local key the ABP JwtBearer handler intentionally does NOT hold (it only
        // validates signed ABP JWS tokens via JWKS) -> it logs "IDX10609: Decryption failed. No Keys tried".
        // The endpoint validates the token itself via SessionTokenService, so this is pure log noise. Make the
        // bearer handler SKIP JWE-shaped tokens so it never attempts a decrypt. ABP access tokens are JWS
        // (3 segments / 2 dots) and are unaffected. (Do NOT give the bearer the POS key: that would let a POS
        // session token authenticate as a backoffice ABP identity -> privilege escalation.)
        context.Services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
        {
            options.Events ??= new JwtBearerEvents();
            var previous = options.Events.OnMessageReceived;
            options.Events.OnMessageReceived = async ctx =>
            {
                if (previous != null) { await previous(ctx); }
                if (ctx.Result != null) { return; } // a prior handler already decided — respect it

                var authz = ctx.Request.Headers.Authorization.ToString();
                if (authz.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                {
                    var token = authz.Substring("Bearer ".Length).Trim();
                    var dots = 0;
                    foreach (var c in token) { if (c == '.') { dots++; } }
                    if (dots == 4) // JWE (POS session token) — never meant for the ABP bearer
                    {
                        ctx.NoResult(); // don't attempt decrypt, don't emit a Fail (no IDX10609 log)
                    }
                }
            };
        });
    }

    private void ConfigureVirtualFileSystem()
    {
        Configure<AbpVirtualFileSystemOptions>(options =>
        {
            options.FileSets.AddEmbedded<CMIBillsPOSAuthenticationModule>();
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
                    {"POSAuthentication", "POSAuthentication Service API"}
                },
                options =>
                {
                    options.SwaggerDoc("v1", new OpenApiInfo { Title = "POSAuthentication API", Version = "v1" });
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

    //    context.Services.AddAbpDbContext<POSAuthenticationDbContext>(options =>
    //    {
    //        options.AddDefaultRepositories();
    //        options.AddRepository<AuthChallenge, AuthChallenges.EfCoreAuthChallengeRepository>();

    //        options.AddRepository<Terminal, Terminals.EfCoreTerminalRepository>();

    //    });

    //    Configure<AbpDbContextOptions>(options =>
    //    {
    //        options.Configure(opts =>
    //        {
    //            /* Sets default DBMS for this service */
    //            opts.UseNpgsql();
    //        });

    //        options.Configure<POSAuthenticationDbContext>(c =>
    //        {
    //            c.UseNpgsql(b =>
    //            {
    //                b.MigrationsHistoryTable("__POSAuthentication_Migrations");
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
        var connString = configuration.GetConnectionString("POSAuthentication");
        if (string.IsNullOrWhiteSpace(connString))
            throw new InvalidOperationException("PostgreSQL connection string 'POSAuthentication' is not configured.");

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
        context.Services.AddAbpDbContext<POSAuthenticationDbContext>(options =>
        {
            options.AddDefaultRepositories();
            options.AddRepository<AuthChallenge, AuthChallenges.EfCoreAuthChallengeRepository>();
            options.AddRepository<Terminal, Terminals.EfCoreTerminalRepository>();
        });

        // 3?? Configure EF provider
        Configure<AbpDbContextOptions>(options =>
        {
            options.Configure(opts =>
            {
                /* Sets default DBMS for this service */
                opts.UseNpgsql();
            });

            options.Configure<POSAuthenticationDbContext>(c =>
            {
                c.UseNpgsql(b =>
                {
                    b.MigrationsHistoryTable("__POSAuthentication_Migrations");
                });
            });
        });
    }

    private void ConfigureOracleDatabase(ServiceConfigurationContext context, IConfiguration configuration)
    {
        var connString = configuration.GetConnectionString("Or_POSAuthentication");
        if (string.IsNullOrWhiteSpace(connString))
            throw new InvalidOperationException("Oracle connection string 'Or_POSAuthentication' is not configured.");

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
        context.Services.AddAbpDbContext<POSAuthenticationDbContext>(options =>
        {
            options.AddDefaultRepositories();
            options.AddRepository<AuthChallenge, AuthChallenges.EfCoreAuthChallengeRepository>();
            options.AddRepository<Terminal, Terminals.EfCoreTerminalRepository>();
        });

        // 3?? Configure EF provider for Oracle
        Configure<AbpDbContextOptions>(options =>
        {
            options.Configure(opts =>
            {
                /* Sets default DBMS for this service */
                opts.UseOracle(x => x.UseOracleSQLCompatibility(compatibility));
            });

            options.Configure<POSAuthenticationDbContext>(c =>
            {
                c.DbContextOptions.UseOracle(connString, b =>
                {
                    b.MigrationsHistoryTable("__POSAuthentication_Migrations");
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
                config.UseDbContext<POSAuthenticationDbContext>();
            });

            options.Outboxes.Configure(config =>
            {
                config.UseDbContext<POSAuthenticationDbContext>();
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
        context.Services.AddAutoMapperObjectMapper<CMIBillsPOSAuthenticationModule>();

        Configure<AbpAutoMapperOptions>(options =>
        {
            options.AddMaps<CMIBillsPOSAuthenticationModule>(validate: true);
        });
    }

    private void ConfigureAutoControllers()
    {
        Configure<AbpAspNetCoreMvcOptions>(options =>
        {
            options
                .ConventionalControllers
                .Create(typeof(CMIBillsPOSAuthenticationModule).Assembly, opts =>
                {
                    opts.RemoteServiceName = POSAuthenticationRemoteServiceConsts.RemoteServiceName;
                    opts.RootPath = POSAuthenticationRemoteServiceConsts.ModuleName;
                });
        });
    }

    private static void ConfigureSwaggerUI(SwaggerUIOptions options, IConfiguration configuration)
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "POSAuthentication API");
        options.OAuthClientId(configuration["AuthServer:SwaggerClientId"]);
        options.OAuthScopes("POSAuthentication");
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

        context.Services.AddGrpcClient<MerchantConfigPublic.MerchantConfigPublicClient>((services, options) =>
        {
            //var merchantConfigGrpcUrl = "http://192.168.88.132:7005";
            var merchantConfigGrpcUrl = configuration["RemoteServices:MerchantConfigurationService:GrpcUrl"];
            options.Address = new Uri(merchantConfigGrpcUrl);

        })
        .AddInterceptor<GrpcCorrelationIdClientInterceptor>();

        context.Services.AddGrpcClient<NotificationPublic.NotificationPublicClient>((services, options) =>
        {
            //var notificationGrpcUrl = "http://192.168.88.132:7008";
            var notificationGrpcUrl = configuration["RemoteServices:NotificationService:GrpcUrl"];
            options.Address = new Uri(notificationGrpcUrl);

        })
        .AddInterceptor<GrpcCorrelationIdClientInterceptor>();
    }

}