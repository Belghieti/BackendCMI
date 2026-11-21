using CMIBills.ThemeManagement.Data;
using CMIBills.ThemeManagement.HealthChecks;
using CMIBills.ThemeManagement.Permissions;
using Medallion.Threading;
using Medallion.Threading.Redis;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using Prometheus;
using StackExchange.Redis;
using Swashbuckle.AspNetCore.SwaggerUI;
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
using static Org.BouncyCastle.Bcpg.Attr.ImageAttrib;

namespace CMIBills.ThemeManagement;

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
    typeof(CMIBillsThemeManagementContractsModule),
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
public class CMIBillsThemeManagementModule : AbpModule
{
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
        ConfigureIntegrationServices();
        ConfigureAntiForgery(env);
        ConfigureVirtualFileSystem();
        ConfigureObjectMapper(context);
        ConfigureAutoControllers();
        ConfigurePermissionManagement();
        ConfigureDynamicClaims(context);
        ConfigureHealthChecks(context);

        // Note: Les services sont automatiquement enregistrés par ABP via les conventions suivantes:
        // - ApplicationService héritant de IApplicationService
        // - DomainService héritant de DomainService
        // - Repositories via AddDefaultRepositories() dans ConfigureDatabase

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
        
        if (IsSwaggerEnabled(configuration))
        {
            app.UseSwagger();
            app.UseSwaggerUI(options => { ConfigureSwaggerUI(options, configuration); });
        }
        
        app.UseAuthentication();
        app.UseMultiTenancy();
        app.UseAuthorization();
        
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
            .GetRequiredService<ThemeManagementRuntimeDatabaseMigrator>()
            .CheckAndApplyDatabaseMigrationsAsync();
    }
    
    private ConnectionMultiplexer CreateRedisConnection(IConfiguration configuration)
    {
        return ConnectionMultiplexer.Connect(configuration["Redis:Configuration"]);
    }

    private void ConfigureHealthChecks(ServiceConfigurationContext context)
    {
        context.Services.AddThemeManagementHealthChecks();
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
            options.FileSets.AddEmbedded<CMIBillsThemeManagementModule>();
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
            context.Services.AddSwaggerGen(
                options =>
                {
                    options.SwaggerDoc("v1", new OpenApiInfo
                    {
                        Title = "ThemeManagement API",
                        Version = "v1.0.0",
                        Description = @"
# 🎨 ThemeManagement API v1.0.0

Service de gestion des thèmes visuels pour les créanciers du système CMI Bills.

## 🚀 Fonctionnalités

- **CRUD complet** des thèmes de créanciers
- **Personnalisation avancée** des couleurs, typographie et éléments UI
- **Audit automatique** et traçabilité complète
- **API REST** avec documentation OpenAPI complète
- **Monitoring** et health checks intégrés

## 📋 Endpoints Principaux

### Thèmes
- `GET /api/theme` - Liste paginée des thèmes
- `POST /api/theme` - Créer un nouveau thème
- `GET /api/theme/{creditorId}` - Obtenir un thème par ID
- `PUT /api/theme/{creditorId}` - Mettre à jour un thème
- `DELETE /api/theme/{creditorId}` - Supprimer un thème

### Gestion
- `GET /api/theme/health` - Health check du service
- `GET /api/theme/diagnostic` - Diagnostic complet
- `GET /api/theme/active` - Thèmes actifs uniquement
- `GET /api/theme/statistics` - Statistiques détaillées
- `GET /api/theme/export` - Export complet des données

## 🔒 Authentification

Utilisez un **Bearer Token JWT** pour accéder aux endpoints protégés.

## 📞 Support

Pour plus d'informations, contactez l'équipe CMI Bills.

---
*Service : ThemeManagement v2.1.0 | ABP.IO Compliant | Production Ready*
                        ",
                        Contact = new OpenApiContact
                        {
                            Name = "CMI Bills Support",
                            Email = "support@cmibills.ma",
                            Url = new Uri("https://docs.cmibills.ma")
                        },
                        License = new OpenApiLicense
                        {
                            Name = "CMI Bills License",
                            Url = new Uri("https://cmibills.ma/license")
                        }
                    });

                    // Configuration des schémas de sécurité
                    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                    {
                        Description = "JWT Authorization header using the Bearer scheme. Example: \"Authorization: Bearer {token}\"",
                        Name = "Authorization",
                        In = ParameterLocation.Header,
                        Type = SecuritySchemeType.ApiKey,
                        Scheme = "Bearer"
                    });

                    options.AddSecurityRequirement(new OpenApiSecurityRequirement
                    {
                        {
                            new OpenApiSecurityScheme
                            {
                                Reference = new OpenApiReference
                                {
                                    Type = ReferenceType.SecurityScheme,
                                    Id = "Bearer"
                                }
                            },
                            Array.Empty<string>()
                        }
                    });

                    // Activer les commentaires XML
                    var xmlFile = $"{typeof(CMIBillsThemeManagementModule).Assembly.GetName().Name}.xml";
                    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
                    if (File.Exists(xmlPath))
                    {
                        options.IncludeXmlComments(xmlPath);
                    }

                    // Group endpoints par fonctionnalité
                    options.TagActionsBy(api => new[] { api.GroupName ?? api.ActionDescriptor.RouteValues["controller"] });
                    options.DocInclusionPredicate((name, api) => true);

                    // Personnaliser les réponses d'erreur
                    options.MapType<UserFriendlyException>(() => new OpenApiSchema
                    {
                        Type = "object",
                        Properties = new Dictionary<string, OpenApiSchema>
                        {
                            ["error"] = new OpenApiSchema { Type = "object", Description = "Error details" },
                            ["message"] = new OpenApiSchema { Type = "string", Description = "Error message" },
                            ["details"] = new OpenApiSchema { Type = "string", Description = "Additional error details" }
                        }
                    });

                    // Activer les exemples de requêtes/réponses
                    options.UseInlineDefinitionsForEnums();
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

    //    context.Services.AddAbpDbContext<ThemeManagementDbContext>(options =>
    //    {
    //        options.AddDefaultRepositories(includeAllEntities: true);

    //        // Enregistrer les repositories personnalisés
    //        options.AddRepository<Entities.CreditorThemes.CreditorTheme, Data.CreditorThemes.EfCoreCreditorThemeRepository>();
    //    });

    //    Configure<AbpDbContextOptions>(options =>
    //    {
    //        options.Configure(opts =>
    //        {
    //            /* Sets default DBMS for this service */
    //            opts.UseNpgsql();
    //        });

    //        options.Configure<ThemeManagementDbContext>(c =>
    //        {
    //            c.UseNpgsql(b =>
    //            {
    //                b.MigrationsHistoryTable("__ThemeManagement_Migrations");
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
        var connString = configuration.GetConnectionString("ThemeManagement");
        if (string.IsNullOrWhiteSpace(connString))
            throw new InvalidOperationException("PostgreSQL connection string 'ThemeManagement' is not configured.");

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
        context.Services.AddAbpDbContext<ThemeManagementDbContext>(options =>
        {
            options.AddDefaultRepositories();
            options.AddRepository<Entities.CreditorThemes.CreditorTheme, Data.CreditorThemes.EfCoreCreditorThemeRepository>();
        });


        Configure<AbpDbContextOptions>(options =>
        {
            options.Configure(opts =>
            {
                /* Sets default DBMS for this service */
                opts.UseNpgsql();
            });

            options.Configure<ThemeManagementDbContext>(c =>
            {
                c.UseNpgsql(b =>
                {
                    b.MigrationsHistoryTable("__ThemeManagement_Migrations");
                });
            });
        });

    }

    private void ConfigureOracleDatabase(ServiceConfigurationContext context, IConfiguration configuration)
    {
        var connString = configuration.GetConnectionString("Or_ThemeManagement");
        if (string.IsNullOrWhiteSpace(connString))
            throw new InvalidOperationException("Oracle connection string 'Or_ThemeManagement' is not configured.");

        // Read Oracle version from configuration, fallback to 21
        var oracleVersion = configuration.GetValue<int?>("Database:Oracle:Version") ?? 21;
        var compatibility = oracleVersion switch
        {
            23 => OracleSQLCompatibility.DatabaseVersion23,
            21 => OracleSQLCompatibility.DatabaseVersion21,
            19 => OracleSQLCompatibility.DatabaseVersion19,
            _ => OracleSQLCompatibility.DatabaseVersion21
        };

        // Map ABP module connections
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
        context.Services.AddAbpDbContext<ThemeManagementDbContext>(options =>
        {
            options.AddDefaultRepositories();
            options.AddRepository<Entities.CreditorThemes.CreditorTheme, Data.CreditorThemes.EfCoreCreditorThemeRepository>();
        });

        //  Configure EF provider for this DbContext
        Configure<AbpDbContextOptions>(options =>
        {
            options.Configure(opts =>
            {
                /* Sets default DBMS for this service */
                opts.UseOracle(x => x.UseOracleSQLCompatibility(compatibility));
            });

            options.Configure<ThemeManagementDbContext>(c =>
            {
                c.DbContextOptions.UseOracle(connString, b =>
                {
                    b.MigrationsHistoryTable("__ThemeManagement_Migrations");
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
                config.UseDbContext<ThemeManagementDbContext>();
            });

            options.Outboxes.Configure(config =>
            {
                config.UseDbContext<ThemeManagementDbContext>();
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
        context.Services.AddAutoMapperObjectMapper<CMIBillsThemeManagementModule>();

        Configure<AbpAutoMapperOptions>(options =>
        {
            options.AddMaps<CMIBillsThemeManagementModule>(validate: true);
        });
    }
    
    private void ConfigureAutoControllers()
    {
        Configure<AbpAspNetCoreMvcOptions>(options =>
        {
            options
                .ConventionalControllers
                .Create(typeof(CMIBillsThemeManagementModule).Assembly, opts =>
                {
                    opts.RemoteServiceName = ThemeManagementRemoteServiceConsts.RemoteServiceName;
                    opts.RootPath = ThemeManagementRemoteServiceConsts.ModuleName;
                });
        });
    }
    
    private static void ConfigureSwaggerUI(SwaggerUIOptions options, IConfiguration configuration)
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "ThemeManagement API");
        options.RoutePrefix = "swagger";
        options.DocumentTitle = "ThemeManagement API";
        options.DisplayRequestDuration();
        options.EnableDeepLinking();
        options.EnableFilter();
        options.ShowExtensions();
        // Temporairement désactiver OAuth pour permettre l'accès à Swagger UI
        // options.OAuthClientId(configuration["AuthServer:SwaggerClientId"]);
        // options.OAuthScopes("ThemeManagement");
    }
    
    private static bool IsSwaggerEnabled(IConfiguration configuration)
    {
        return bool.Parse(configuration["Swagger:IsEnabled"] ?? "true");
    }

    private void ConfigurePermissionManagement()
    {
        Configure<PermissionManagementOptions>(options =>
        {
            options.IsDynamicPermissionStoreEnabled = true;
        });
    }
    
    private void ConfigureDynamicClaims(ServiceConfigurationContext context)
    {
        context.Services.Configure<AbpClaimsPrincipalFactoryOptions>(options =>
        {
            options.IsDynamicClaimsEnabled = true;
        });
    }

}
