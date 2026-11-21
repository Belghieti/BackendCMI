using CMIBills.AuthServer.Factories;
using CMIBills.AuthServer.Grpc.Interceptors;
using CMIBills.AuthServer.HealthChecks;
using CMIBills.AuthServer.Middleware;
using CMIBills.AuthServer.Services;
using CMIBills.AuthServer.Utils;
using CMIBills.MerchantConfiguration;
using CMIBills.POSAuthentication;
using Medallion.Threading;
using Medallion.Threading.Redis;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.OpenApi.Models;
using OpenIddict.Server;
using OpenIddict.Server.AspNetCore;
using Prometheus;
using StackExchange.Redis;
using System.Security.Cryptography.X509Certificates;
using Volo.Abp;
using Volo.Abp.Account;
using Volo.Abp.Account.Public.Web;
using Volo.Abp.Account.Public.Web.ExternalProviders;
using Volo.Abp.Account.Web;
using Volo.Abp.AspNetCore.Mvc.AntiForgery;
using Volo.Abp.AspNetCore.Mvc.UI.Bundling;
using Volo.Abp.AspNetCore.Mvc.UI.Theme.LeptonX;
using Volo.Abp.AspNetCore.Mvc.UI.Theme.LeptonX.Bundling;
using Volo.Abp.AspNetCore.Mvc.UI.Theme.Shared;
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
using Volo.Abp.EntityFrameworkCore.Oracle;
using Volo.Abp.EntityFrameworkCore.PostgreSql;
using Volo.Abp.EventBus.RabbitMq;
using Volo.Abp.FeatureManagement;
using Volo.Abp.FeatureManagement.EntityFrameworkCore;
using Volo.Abp.Identity;
using Volo.Abp.Identity.EntityFrameworkCore;
using Volo.Abp.LanguageManagement;
using Volo.Abp.LanguageManagement.EntityFrameworkCore;
using Volo.Abp.LeptonX.Shared;
using Volo.Abp.LeptonXTheme.Management;
using Volo.Abp.Modularity;
using Volo.Abp.MultiTenancy;
using Volo.Abp.OpenIddict;
using Volo.Abp.OpenIddict.EntityFrameworkCore;
using Volo.Abp.PermissionManagement;
using Volo.Abp.PermissionManagement.EntityFrameworkCore;
using Volo.Abp.Security.Claims;
using Volo.Abp.SettingManagement;
using Volo.Abp.SettingManagement.EntityFrameworkCore;
using Volo.Abp.Studio.Client.AspNetCore;
using Volo.Abp.Swashbuckle;
using Volo.Abp.UI.Navigation.Urls;
using Volo.Saas;
using Volo.Saas.EntityFrameworkCore;
using Volo.Saas.Host;

namespace CMIBills.AuthServer;

[DependsOn(
    typeof(AbpAuditLoggingEntityFrameworkCoreModule),
    typeof(SaasEntityFrameworkCoreModule),
    typeof(BlobStoringDatabaseEntityFrameworkCoreModule),
    typeof(AbpPermissionManagementEntityFrameworkCoreModule),
    typeof(AbpFeatureManagementEntityFrameworkCoreModule),
    typeof(AbpSettingManagementEntityFrameworkCoreModule),
    typeof(LanguageManagementEntityFrameworkCoreModule),
    typeof(AbpIdentityProEntityFrameworkCoreModule),
    typeof(AbpOpenIddictProEntityFrameworkCoreModule),
    typeof(AbpEntityFrameworkCorePostgreSqlModule),
    typeof(AbpEntityFrameworkCoreOracleModule),
    typeof(AbpAccountPublicWebOpenIddictModule),
    typeof(AbpAccountPublicHttpApiModule),
    typeof(AbpAccountPublicApplicationModule),
    typeof(AbpAccountAdminHttpApiModule),
    typeof(AbpAccountAdminApplicationModule),
    typeof(SaasHostApplicationContractsModule),
    typeof(AbpAspNetCoreMvcUiLeptonXThemeModule),
    typeof(LeptonXThemeManagementDomainModule),
    typeof(AbpAutofacModule),
    typeof(AbpAspNetCoreSerilogModule),
    typeof(AbpSwashbuckleModule),
    typeof(AbpEventBusRabbitMqModule),
    typeof(AbpBackgroundJobsRabbitMqModule),
    typeof(AbpCachingStackExchangeRedisModule),
    typeof(AbpDistributedLockingModule),
    typeof(AbpStudioClientAspNetCoreModule)
)]
public class CMIBillsAuthServerModule : AbpModule
{
    public override void PreConfigureServices(ServiceConfigurationContext context)
    {
        var hostingEnvironment = context.Services.GetHostingEnvironment();
        var configuration = context.Services.GetConfiguration();

        PreConfigureOpenIddict(configuration, hostingEnvironment);
    }

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var configuration = context.Services.GetConfiguration();
        var env = context.Services.GetHostingEnvironment();

        var redis = CreateRedisConnection(configuration);

        // 🔹 NEW: Register client type context and providers for conditional authorization
        context.Services.AddScoped<IClientTypeContext, ClientTypeContext>();
        context.Services.AddScoped<SoftPosClientTypeProvider>();
        context.Services.AddScoped<TerminalClientTypeProvider>();

        Configure<LeptonXThemeMvcOptions>(options =>
        {
            options.ApplicationLayout = LeptonXMvcLayouts.TopMenu;
        });
        ConfigurePII(configuration);
        ConfigureOpenIddict(configuration);
        ConfigureDatabase(context);
        ConfigureDistributedCache(configuration);
        ConfigureDataProtection(context, configuration, redis);
        ConfigureDistributedLock(context, redis);
        ConfigureSwagger(context, configuration);
        ConfigureSameSiteCookiePolicy(context);
        ConfigureBundles();
        ConfigureMultiTenancy();
        ConfigureUrls(configuration);
        ConfigureCors(context, configuration);
        ConfigureEmailSender(context);
        ConfigureLeptonXTheme();
        ConfigureImpersonation();
        ConfigureAntiForgery(configuration, env);
        ConfigureDynamicClaims(context);
        ConfigureHealthChecks(context);

        ConfigureGrpcClients(context);
        ConfigureRateLimiter(context, configuration);
    }

    private void ConfigureRateLimiter(ServiceConfigurationContext context, IConfiguration configuration)
    {
        context.Services.AddAuthServerRateLimiter(configuration);
    }

    public override void OnApplicationInitialization(ApplicationInitializationContext context)
    {
        var app = context.GetApplicationBuilder();
        var env = context.GetEnvironment();
        var configuration = context.ServiceProvider.GetRequiredService<IConfiguration>();

        app.UseForwardedHeaders();

        if (env.IsDevelopment())
        {
            app.UseDeveloperExceptionPage();
        }

        app.UseAbpRequestLocalization();
        app.UseMiddleware<ClientTypeMiddleware>();

        if (!env.IsDevelopment())
        {
            app.UseErrorPage();
        }

        app.UseCorrelationId();
        app.UseStaticFiles();
        //app.UseAbpStudioLink();
        app.UseRouting();
        app.UseRateLimiter();
        app.UseAbpSecurityHeaders();
        app.UseCors();
        app.UseCookiePolicy();
        app.UseHttpMetrics();
        app.UseAuthentication();
        app.UseAbpOpenIddictValidation();
        app.UseMultiTenancy();
        app.UseAbpSerilogEnrichers();
        app.UseUnitOfWork();
        app.UseDynamicClaims();
        app.UseAuthorization();
        app.UseSwagger();
        app.UseAbpSwaggerUI(options =>
        {
            options.SwaggerEndpoint("/swagger/v1/swagger.json", "AuthServer API");
            options.OAuthClientId(configuration["AuthServer:SwaggerClientId"]);
        });
        app.UseAuditing();
        app.UseConfiguredEndpoints(endpoints =>
        {
            endpoints.MapMetrics();
        });
    }

    private void PreConfigureOpenIddict(IConfiguration configuration, IWebHostEnvironment hostingEnvironment)
    {
        PreConfigure<OpenIddictBuilder>(builder =>
        {
            builder.AddValidation(options =>
            {
                options.AddAudiences("AuthServer");
                options.UseLocalServer();
                options.UseAspNetCore();

            });
            PreConfigure<OpenIddictServerBuilder>(builder =>
            {
                builder.SetAccessTokenLifetime(TimeSpan.FromMinutes(120));
            });
        });

        if (!hostingEnvironment.IsDevelopment())
        {
            PreConfigure<AbpOpenIddictAspNetCoreOptions>(options =>
            {
                options.AddDevelopmentEncryptionAndSigningCertificate = false;
            });

            PreConfigure<OpenIddictServerBuilder>(serverBuilder =>
            {
                serverBuilder.AddProductionEncryptionAndSigningCertificate("openiddict.pfx", configuration["AuthServer:CertificatePassPhrase"]!);
                serverBuilder.SetIssuer(new Uri(configuration["AuthServer:Authority"]!));
            });
        }
    }

    private ConnectionMultiplexer CreateRedisConnection(IConfiguration configuration)
    {
        return ConnectionMultiplexer.Connect(configuration["Redis:Configuration"]);
    }

    private void ConfigurePII(IConfiguration configuration)
    {
        if (configuration.GetValue<bool>(configuration["App:EnablePII"] ?? "false"))
        {
            Microsoft.IdentityModel.Logging.IdentityModelEventSource.ShowPII = true;
            Microsoft.IdentityModel.Logging.IdentityModelEventSource.LogCompleteSecurityArtifact = true;
        }
    }

    private void ConfigureHealthChecks(ServiceConfigurationContext context)
    {
        context.Services.AddAuthServerHealthChecks();
    }

    private void ConfigureOpenIddict(IConfiguration configuration)
    {
        if (!configuration.GetValue<bool>(configuration["AuthServer:RequireHttpsMetadata"]))
        {
            Configure<OpenIddictServerAspNetCoreOptions>(options =>
            {
                options.DisableTransportSecurityRequirement = true;
            });
        }

        // Trust the TLS-terminating reverse proxy (nginx) so the app sees the real https scheme
        // → Secure cookies + correct https URL/redirect generation (QID 13162, 150319).
        // Applied ALWAYS (not only in http mode). KnownNetworks/KnownProxies are cleared because
        // the app is only reachable via nginx; pair with firewalling the raw :44306 port (Wave 3).
        Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedFor;
            options.KnownNetworks.Clear();
            options.KnownProxies.Clear();
        });
    }

    // private void ConfigureDatabase()
    // {
    //     Configure<AbpDbConnectionOptions>(options =>
    //     {
    //         options.Databases.Configure("AdministrationService", database =>
    //         {
    //             database.MappedConnections.Add(AbpPermissionManagementDbProperties.ConnectionStringName);
    //             database.MappedConnections.Add(AbpFeatureManagementDbProperties.ConnectionStringName);
    //             database.MappedConnections.Add(AbpSettingManagementDbProperties.ConnectionStringName);
    //         });

    //         options.Databases.Configure("IdentityService", database =>
    //         {
    //             database.MappedConnections.Add(AbpIdentityDbProperties.ConnectionStringName);
    //             database.MappedConnections.Add(AbpOpenIddictDbProperties.ConnectionStringName);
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

    //     Configure<AbpDbContextOptions>(options =>
    //     {
    //         options.Configure(opts =>
    //         {
    //             opts.UseNpgsql();
    //         });

    //     });
    // }


    private void ConfigureDatabase(ServiceConfigurationContext context)
    {
        var configuration = context.Services.GetConfiguration();
        var useOracle = configuration.GetValue<bool>("Database:Oracle:IsEnabled");

        if (useOracle)
            ConfigureOracleDatabase(configuration);
        else
            ConfigurePostgresDatabase();
    }


    private void ConfigurePostgresDatabase()
    {
        Configure<AbpDbConnectionOptions>(options =>
        {
            options.Databases.Configure("AdministrationService", database =>
            {
                database.MappedConnections.Add(AbpPermissionManagementDbProperties.ConnectionStringName);
                database.MappedConnections.Add(AbpFeatureManagementDbProperties.ConnectionStringName);
                database.MappedConnections.Add(AbpSettingManagementDbProperties.ConnectionStringName);
            });

            options.Databases.Configure("IdentityService", database =>
            {
                database.MappedConnections.Add(AbpIdentityDbProperties.ConnectionStringName);
                database.MappedConnections.Add(AbpOpenIddictDbProperties.ConnectionStringName);
            });

            options.Databases.Configure("AuditLoggingService", database =>
            {
                database.MappedConnections.Add(AbpAuditLoggingDbProperties.ConnectionStringName);
            });

            options.Databases.Configure("SaasService", database =>
            {
                database.MappedConnections.Add(SaasDbProperties.ConnectionStringName);
            });

            options.Databases.Configure("LanguageService", database =>
            {
                database.MappedConnections.Add(LanguageManagementDbProperties.ConnectionStringName);
            });
        });

        Configure<AbpDbContextOptions>(options =>
        {
            options.Configure(opts =>
            {
                opts.UseNpgsql();
            });

        });
    }

    private void ConfigureOracleDatabase(IConfiguration configuration)
    {
        var oracleVersion = configuration.GetValue<int?>("Database:Oracle:Version") ?? 21;
        var compatibility = oracleVersion switch
        {
            23 => OracleSQLCompatibility.DatabaseVersion23,
            21 => OracleSQLCompatibility.DatabaseVersion21,
            19 => OracleSQLCompatibility.DatabaseVersion19,
            _ => OracleSQLCompatibility.DatabaseVersion21
        };

        Configure<AbpDbConnectionOptions>(options =>
        {
            options.Databases.Configure("Or_AdministrationService", database =>
            {
                database.MappedConnections.Add(AbpPermissionManagementDbProperties.ConnectionStringName);
                database.MappedConnections.Add(AbpFeatureManagementDbProperties.ConnectionStringName);
                database.MappedConnections.Add(AbpSettingManagementDbProperties.ConnectionStringName);
            });

            options.Databases.Configure("Or_IdentityService", database =>
            {
                database.MappedConnections.Add(AbpIdentityDbProperties.ConnectionStringName);
                database.MappedConnections.Add(AbpOpenIddictDbProperties.ConnectionStringName);
            });

            options.Databases.Configure("Or_AuditLoggingService", database =>
            {
                database.MappedConnections.Add(AbpAuditLoggingDbProperties.ConnectionStringName);
            });

            options.Databases.Configure("Or_SaasService", database =>
            {
                database.MappedConnections.Add(SaasDbProperties.ConnectionStringName);
            });

            options.Databases.Configure("Or_LanguageService", database =>
            {
                database.MappedConnections.Add(LanguageManagementDbProperties.ConnectionStringName);
            });
        });

        Configure<AbpDbContextOptions>(options =>
        {
            options.Configure(opts =>
            {
                opts.UseOracle(x => x.UseOracleSQLCompatibility(compatibility));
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

    private void ConfigureSwagger(ServiceConfigurationContext context, IConfiguration configuration)
    {
        context.Services.AddAbpSwaggerGenWithOAuth(
            authority: configuration["AuthServer:Authority"],
            scopes: new Dictionary<string, string>
            {
                {"AuthServer", "AuthServer API"}
            },
            options =>
            {
                options.SwaggerDoc("v1", new OpenApiInfo { Title = "AuthServer API", Version = "v1" });
                options.DocInclusionPredicate((_, _) => true);
                options.CustomSchemaIds(type => type.FullName);
            });
    }

    private static void ConfigureSameSiteCookiePolicy(ServiceConfigurationContext context)
    {
        context.Services.AddSameSiteCookiePolicy();
    }

    private void ConfigureBundles()
    {
        Configure<AbpBundlingOptions>(options =>
        {
            options.StyleBundles.Configure(
                LeptonXThemeBundles.Styles.Global,
                bundle =>
                {
                    bundle.AddFiles("/global-styles.css");
                }
            );

            options.ScriptBundles.Configure(
                LeptonXThemeBundles.Scripts.Global,
                bundle =>
                {
                    bundle.AddFiles("/global-scripts.js");
                }
            );
        });
    }

    private void ConfigureMultiTenancy()
    {
        Configure<AbpMultiTenancyOptions>(options =>
        {
            options.IsEnabled = true;
        });
    }

    private void ConfigureUrls(IConfiguration configuration)
    {
        Configure<AppUrlOptions>(options =>
        {
            options.Applications["MVC"].RootUrl = configuration["App:SelfUrl"];
            options.RedirectAllowedUrls.AddRange(configuration["App:RedirectAllowedUrls"]
                .Split(',', StringSplitOptions.RemoveEmptyEntries));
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

    private void ConfigureEmailSender(ServiceConfigurationContext context)
    {
#if DEBUG
        context.Services.Replace(ServiceDescriptor.Singleton<IEmailSender, NullEmailSender>());
#endif
    }

    private void ConfigureLeptonXTheme()
    {
        Configure<LeptonXThemeOptions>(options =>
        {
            options.DefaultStyle = LeptonXStyleNames.System;
        });
    }

    private void ConfigureImpersonation()
    {
        Configure<AbpAccountOptions>(options =>
        {
            options.TenantAdminUserName = "admin";
            options.ImpersonationTenantPermission = SaasHostPermissions.Tenants.Impersonation;

            //For impersonation in Identity module
            options.ImpersonationUserPermission = IdentityPermissions.Users.Impersonation;
        });
    }

    private void ConfigureAntiForgery(IConfiguration configuration, IWebHostEnvironment env)
    {
        if (env.IsDevelopment() && IsLocalhost(configuration))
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

    private void ConfigureDynamicClaims(ServiceConfigurationContext context)
    {
        context.Services.Configure<AbpClaimsPrincipalFactoryOptions>(options =>
        {
            options.IsDynamicClaimsEnabled = true;

        });

        context.Services.AddTransient<IUserClaimsPrincipalFactory<Volo.Abp.Identity.IdentityUser>, TerminalUserClaimsPrincipalFactory>();

        Configure<AbpOpenIddictClaimsPrincipalOptions>(options =>
        {
            options.ClaimsPrincipalHandlers.Add<CustomClaimsDestinationHandler>();
        });
    }

    private static bool IsLocalhost(IConfiguration configuration)
    {
        return configuration["App:SelfUrl"]!.RemovePreFix("http://", "https://").StartsWith("localhost");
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
        context.Services.AddGrpcClient<CMIBills.POSAuthentication.POSAuthenticationPublic.POSAuthenticationPublicClient>((services, options) =>
        {
            var posAuthGrpcUrl = configuration["RemoteServices:POSAuthenticationService:GrpcUrl"];
            options.Address = new Uri(posAuthGrpcUrl);
        })
        .AddInterceptor<GrpcCorrelationIdClientInterceptor>();

        // Register POSAuthenticationService
        context.Services.AddScoped<CMIBills.AuthServer.Grpc.InBound.Services.POSAuthenticationService>();
    }


    //private void PreConfigureDynamicTokenLifetime(ServiceConfigurationContext context)
    //{
    //    // Register the custom token lifetime handler
    //    PreConfigure<OpenIddictServerOptions>(options =>
    //    {
    //        // Add our custom handler at a high priority to ensure it runs early
    //        options.Handlers.Add(OpenIddictServerHandlerDescriptor.CreateBuilder<OpenIddictServerEvents.ProcessSignInContext>()
    //            .UseScopedHandler<DynamicTokenLifetimeHandler>()
    //            .SetOrder(int.MinValue) // Run before built-in handlers
    //            .SetType(OpenIddictServerHandlerType.BuiltIn)
    //            .Build());
    //    });
    //}

}