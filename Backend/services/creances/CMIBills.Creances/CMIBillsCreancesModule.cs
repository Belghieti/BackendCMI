using CMIBills.Creances.Bills;
using CMIBills.Creances.Data;
using CMIBills.Creances.HealthChecks;
using KeycloakAdapter;
using KeycloakAdapter.Configuration;
using KeycloakAdapter.Extensions;
using Medallion.Threading;
using Medallion.Threading.Redis;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Prometheus;
using StackExchange.Redis;
using Swashbuckle.AspNetCore.SwaggerUI;
using System.Security.Claims;
using System.Text.Json;
using Volo.Abp;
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

namespace CMIBills.Creances;

[DependsOn(
    typeof(BlobStoringDatabaseEntityFrameworkCoreModule),
    typeof(AbpSettingManagementEntityFrameworkCoreModule),
    typeof(AbpEntityFrameworkCorePostgreSqlModule),
    typeof(LanguageManagementEntityFrameworkCoreModule),
    typeof(AbpPermissionManagementEntityFrameworkCoreModule),
    typeof(AbpFeatureManagementEntityFrameworkCoreModule),
    typeof(AbpAuditLoggingEntityFrameworkCoreModule),
    typeof(SaasEntityFrameworkCoreModule),
    typeof(CMIBillsCreancesContractsModule),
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
    typeof(KeycloakAdapterModule)
    )]
public class CMIBillsCreancesModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var configuration = context.Services.GetConfiguration();
        var env = context.Services.GetHostingEnvironment();

        var redis = CreateRedisConnection(configuration);

        ConfigurePII(configuration);
        ConfigureMultiTenancy();

        //ConfigureAuthentication(context, configuration);

        //ConfigureJwtBearer(context, configuration);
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
            .GetRequiredService<CreancesRuntimeDatabaseMigrator>()
            .CheckAndApplyDatabaseMigrationsAsync();
    }

    private ConnectionMultiplexer CreateRedisConnection(IConfiguration configuration)
    {
        return ConnectionMultiplexer.Connect(configuration["Redis:Configuration"]);
    }

    private void ConfigureHealthChecks(ServiceConfigurationContext context)
    {
        context.Services.AddCreancesHealthChecks();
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

    // ? UPDATED: Support both ABP OpenIddict and Keycloak JWT tokens
    //private void ConfigureAuthentication(ServiceConfigurationContext context, IConfiguration configuration)
    //{
    //    var keycloakSection = configuration.GetSection("AuthServer:Keycloak");
    //    if (!keycloakSection.GetValue<bool>("Enabled"))
    //        return;

    //    var authority = keycloakSection["Authority"]!;
    //    var clientId = keycloakSection["ClientId"]!;
    //    var requireHttps = keycloakSection.GetValue<bool>("RequireHttpsMetadata");

    //    context.Services
    //        .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    //        .AddJwtBearer(JwtBearerDefaults.AuthenticationScheme, options =>
    //        {
    //            ConfigureJwtBearer(options, authority, clientId, requireHttps);
    //        });
    //}

    //private static void ConfigureJwtBearer(JwtBearerOptions options, string authority, string clientId, bool requireHttps)
    //{
    //    options.Authority = authority;
    //    options.RequireHttpsMetadata = requireHttps;
    //    options.Audience = clientId;

    //    options.TokenValidationParameters = new TokenValidationParameters
    //    {
    //        ValidateIssuer = true,
    //        ValidIssuer = authority,
    //        ValidateAudience = false,
    //        ValidateLifetime = true,
    //        ValidateIssuerSigningKey = true,
    //        ClockSkew = TimeSpan.FromMinutes(2),
    //        NameClaimType = "preferred_username",
    //        RoleClaimType = ClaimTypes.Role
    //    };

    //    options.Events = new JwtBearerEvents
    //    {
    //        OnTokenValidated = ctx =>
    //        {
    //            if (ctx.Principal?.Identity is not ClaimsIdentity identity)
    //                return Task.CompletedTask;

    //            MapStandardAbpClaims(identity);
    //            AddKeycloakRoles(identity);

    //            return Task.CompletedTask;
    //        },
    //        OnAuthenticationFailed = ctx =>
    //        {
    //            var logger = ctx.HttpContext.RequestServices.GetRequiredService<ILogger<Program>>();
    //            logger.LogError(ctx.Exception, "Keycloak authentication failed");
    //            return Task.CompletedTask;
    //        }
    //    };
    //}

    //private static void MapStandardAbpClaims(ClaimsIdentity identity)
    //{
    //    MapClaim(identity, "sub", AbpClaimTypes.UserId);
    //    MapClaim(identity, "preferred_username", AbpClaimTypes.UserName);
    //    MapClaim(identity, "email", AbpClaimTypes.Email);
    //    MapClaim(identity, "given_name", AbpClaimTypes.Name);
    //    MapClaim(identity, "family_name", AbpClaimTypes.SurName);
    //}

    //private static void MapClaim(ClaimsIdentity identity, string source, string target)
    //{
    //    var value = identity.FindFirst(source)?.Value;
    //    if (!string.IsNullOrEmpty(value) && !identity.HasClaim(target, value))
    //    {
    //        identity.AddClaim(new Claim(target, value));
    //    }
    //}

    //private static void AddKeycloakRoles(ClaimsIdentity identity)
    //{
    //    // ?? Realm-level roles
    //    var realmAccess = identity.FindFirst("realm_access")?.Value;
    //    if (!string.IsNullOrEmpty(realmAccess))
    //        AddRolesFromJson(identity, realmAccess);

    //    // ?? Client-level roles
    //    var resourceAccess = identity.FindFirst("resource_access")?.Value;
    //    if (!string.IsNullOrEmpty(resourceAccess))
    //        AddRolesFromJson(identity, resourceAccess, isResourceAccess: true);

    //    // ?? Mirror into ABP-compatible claims
    //    foreach (var roleClaim in identity.FindAll(ClaimTypes.Role))
    //    {
    //        if (!identity.HasClaim(AbpClaimTypes.Role, roleClaim.Value))
    //            identity.AddClaim(new Claim(AbpClaimTypes.Role, roleClaim.Value));
    //    }
    //}

    //private static void AddRolesFromJson(ClaimsIdentity identity, string json, bool isResourceAccess = false)
    //{
    //    try
    //    {
    //        using var doc = JsonDocument.Parse(json);
    //        if (isResourceAccess)
    //        {
    //            foreach (var client in doc.RootElement.EnumerateObject())
    //            {
    //                if (client.Value.TryGetProperty("roles", out var roles))
    //                {
    //                    foreach (var role in roles.EnumerateArray())
    //                        AddRoleClaim(identity, role.GetString());
    //                }
    //            }
    //        }
    //        else if (doc.RootElement.TryGetProperty("roles", out var realmRoles))
    //        {
    //            foreach (var role in realmRoles.EnumerateArray())
    //                AddRoleClaim(identity, role.GetString());
    //        }
    //    }
    //    catch
    //    {
    //        // Ignore malformed JSON
    //    }
    //}

    //private static void AddRoleClaim(ClaimsIdentity identity, string? roleName)
    //{
    //    if (string.IsNullOrWhiteSpace(roleName)) return;

    //    if (!identity.HasClaim(ClaimTypes.Role, roleName))
    //        identity.AddClaim(new Claim(ClaimTypes.Role, roleName));
    //}



    private void ConfigureVirtualFileSystem()
    {
        Configure<AbpVirtualFileSystemOptions>(options =>
        {
            options.FileSets.AddEmbedded<CMIBillsCreancesModule>();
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
    //    if (!IsSwaggerEnabled(configuration))
    //        return;

    //    var keycloakAuthority = configuration["AuthServer:Keycloak:Authority"];
    //    var clientId = configuration["AuthServer:Keycloak:ClientId"];

    //    context.Services.AddSwaggerGen(options =>
    //    {
    //        options.SwaggerDoc("v1", new OpenApiInfo
    //        {
    //            Title = "Creances API",
    //            Version = "v1"
    //        });

    //        // ? Real Keycloak OIDC endpoints
    //        options.AddSecurityDefinition("oauth2", new OpenApiSecurityScheme
    //        {
    //            Type = SecuritySchemeType.OAuth2,
    //            Flows = new OpenApiOAuthFlows
    //            {
    //                AuthorizationCode = new OpenApiOAuthFlow
    //                {
    //                    AuthorizationUrl = new Uri($"{keycloakAuthority}/protocol/openid-connect/auth"),
    //                    TokenUrl = new Uri($"{keycloakAuthority}/protocol/openid-connect/token"),
    //                    Scopes = new Dictionary<string, string>
    //                {
    //                    {"openid", "OpenID Connect scope"},
    //                    {"profile", "User profile"},
    //                    {"email", "Email access"},
    //                    {"Creances", "Creances Service API"}
    //                }
    //                }
    //            }
    //        });

    //        options.AddSecurityRequirement(new OpenApiSecurityRequirement
    //    {
    //        {
    //            new OpenApiSecurityScheme
    //            {
    //                Reference = new OpenApiReference
    //                {
    //                    Type = ReferenceType.SecurityScheme,
    //                    Id = "oauth2"
    //                }
    //            },
    //            new[] {"openid", "profile", "email", "Creances"}
    //        }
    //    });

    //        options.DocInclusionPredicate((_, _) => true);
    //        options.CustomSchemaIds(type => type.FullName);
    //    });
    //}


    private void ConfigureDatabase(ServiceConfigurationContext context)
    {
        Configure<AbpDbConnectionOptions>(options =>
        {
            options.Databases.Configure("AdministrationService", database =>
            {
                database.MappedConnections.Add(AbpPermissionManagementDbProperties.ConnectionStringName);
                database.MappedConnections.Add(AbpFeatureManagementDbProperties.ConnectionStringName);
                database.MappedConnections.Add(AbpSettingManagementDbProperties.ConnectionStringName);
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

        context.Services.AddAbpDbContext<CreancesDbContext>(options =>
        {
            options.AddDefaultRepositories();
            options.AddRepository<Bill, Bills.EfCoreBillRepository>();

        });

        Configure<AbpDbContextOptions>(options =>
        {
            options.Configure(opts =>
            {
                /* Sets default DBMS for this service */
                opts.UseNpgsql();
            });

            options.Configure<CreancesDbContext>(c =>
            {
                c.UseNpgsql(b =>
                {
                    b.MigrationsHistoryTable("__Creances_Migrations");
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
                config.UseDbContext<CreancesDbContext>();
            });

            options.Outboxes.Configure(config =>
            {
                config.UseDbContext<CreancesDbContext>();
            });
        });
    }

    private void ConfigureIntegrationServices()
    {
        Configure<AbpAspNetCoreMvcOptions>(options =>
        {
            options.ExposeIntegrationServices = true;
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
        context.Services.AddAutoMapperObjectMapper<CMIBillsCreancesModule>();

        Configure<AbpAutoMapperOptions>(options =>
        {
            options.AddMaps<CMIBillsCreancesModule>(validate: true);
        });
    }

    private void ConfigureAutoControllers()
    {
        Configure<AbpAspNetCoreMvcOptions>(options =>
        {
            options
                .ConventionalControllers
                .Create(typeof(CMIBillsCreancesModule).Assembly, opts =>
                {
                    opts.RemoteServiceName = CreancesRemoteServiceConsts.RemoteServiceName;
                    opts.RootPath = CreancesRemoteServiceConsts.ModuleName;
                });
        });
    }

    //private static void ConfigureSwaggerUI(SwaggerUIOptions options, IConfiguration configuration)
    //{
    //    options.SwaggerEndpoint("/swagger/v1/swagger.json", "Creances API");
    //    options.OAuthClientId(configuration["AuthServer:Keycloak:ClientId"]);
    //    options.OAuthUsePkce(); // important for security
    //    options.OAuthScopes("openid", "profile", "email");
    //}


    //private void ConfigureSwagger(ServiceConfigurationContext context, IConfiguration configuration)
    //{
    //    if (!IsSwaggerEnabled(configuration))
    //        return;

    //    var keycloakOptions = configuration.GetSection("AuthServer:Keycloak").Get<KeycloakAuthOptions>();
    //    var swaggerOptions = new KeycloakSwaggerOptions
    //    {
    //        ApiTitle = "My API",
    //        ApiVersion = "v1",
    //        Scopes = new List<string> { "openid", "profile", "email", "MyService" }
    //    };

    //    context.Services.AddSwaggerGen(options =>
    //    {
    //        options.SwaggerDoc("v1", new OpenApiInfo
    //        {
    //            Title = swaggerOptions.ApiTitle,
    //            Version = swaggerOptions.ApiVersion
    //        });

    //        // ? Add Keycloak security
    //        if (keycloakOptions?.Enabled == true)
    //        {
    //            options.AddKeycloakSwaggerSecurity(keycloakOptions, swaggerOptions);
    //        }

    //        options.DocInclusionPredicate((_, _) => true);
    //        options.CustomSchemaIds(type => type.FullName);
    //    });
    //}

    //private static void ConfigureSwaggerUI(SwaggerUIOptions options, IConfiguration configuration)
    //{
    //    options.SwaggerEndpoint("/swagger/v1/swagger.json", "My API");

    //    var keycloakOptions = configuration.GetSection("AuthServer:Keycloak").Get<KeycloakAuthOptions>();
    //    var swaggerOptions = new KeycloakSwaggerOptions
    //    {
    //        Scopes = new List<string> { "openid", "profile", "email", "MyService" }
    //    };

    //    if (keycloakOptions?.Enabled == true)
    //    {
    //        options.UseKeycloakSwaggerUI(keycloakOptions, swaggerOptions);
    //    }
    //}

    private void ConfigureSwagger(ServiceConfigurationContext context, IConfiguration configuration)
    {
        if (!IsSwaggerEnabled(configuration))
            return;

        // ? Read Swagger options from configuration
        var swaggerOptions = configuration.GetSection("AuthServer:Keycloak:Swagger").Get<KeycloakSwaggerOptions>();

        context.Services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = swaggerOptions.ApiTitle,
                Version = swaggerOptions.ApiVersion
            });

            // ? Simple: Just pass configuration, everything is read from appsettings
            options.AddKeycloakSwaggerSecurity(configuration);

            options.DocInclusionPredicate((_, _) => true);
            options.CustomSchemaIds(type => type.FullName);
        });
    }

    private static void ConfigureSwaggerUI(SwaggerUIOptions options, IConfiguration configuration)
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Creances API");

        // ? Simple: Just pass configuration, everything is read from appsettings
        options.UseKeycloakSwaggerUI(configuration);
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
}