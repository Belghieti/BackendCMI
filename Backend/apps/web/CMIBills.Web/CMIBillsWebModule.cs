//using CMIBills.Authentication;
using CMIBills.POSAuthentication;
using CMIBills.Notification;
using CMIBills.Integration;
using CMIBills.Creances;
using CMIBills.MerchantConfiguration;
using CMIBills.Reconciliation;
using CMIBills.Payment;
using CMIBills.Payment.Localization;
using CMIBills.Payment.Permissions;
using Localization.Resources.AbpUi;
using Volo.Abp.Validation.Localization;
using CMIBills.ThemeManagement.Permissions;
using CMIBills.ThemeManagement;
using Volo.Abp.Identity;
using Volo.Abp.Account.Admin.Web;
using Volo.Abp.Identity.Web;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using CMIBills.Web.Navigation;
using Polly;
using Prometheus;
using StackExchange.Redis;
using Volo.Abp;
using Volo.Abp.Account;
using Volo.Abp.Account.LinkUsers;
using Volo.Abp.Account.Pro.Public.Web.Shared;
using Volo.Abp.Account.Public.Web.Impersonation;
using Volo.Abp.AspNetCore.Authentication.OpenIdConnect;
using Volo.Abp.AspNetCore.Mvc.Client;
using Volo.Abp.AspNetCore.Mvc.Localization;
using Volo.Abp.AspNetCore.Mvc.UI.Bundling;
using Volo.Abp.AspNetCore.Mvc.UI.Theme.Shared;
using Volo.Abp.AspNetCore.Mvc.UI.Theme.Shared.Toolbars;
using Volo.Abp.AutoMapper;
using Volo.Abp.AspNetCore.Mvc.UI.Theme.LeptonX;
using Volo.Abp.AspNetCore.Mvc.UI.Theme.LeptonX.Bundling;
using Volo.Abp.LeptonX.Shared;
using Volo.Abp.AspNetCore.Serilog;
using Volo.Abp.Autofac;
using Volo.Abp.Caching;
using Volo.Abp.Caching.StackExchangeRedis;
using Volo.Abp.EventBus.RabbitMq;
using Volo.Abp.FeatureManagement;
using Volo.Abp.Http.Client;
using Volo.Abp.Http.Client.Web;
using Volo.Abp.Http.Client.IdentityModel.Web;
using Volo.Abp.Localization;
using Volo.Abp.Modularity;
using Volo.Abp.MultiTenancy;
using Volo.Abp.PermissionManagement;
using Volo.Abp.SettingManagement;
using Volo.Abp.Studio.Client.AspNetCore;
using Volo.Abp.UI.Navigation;
using Volo.Abp.UI.Navigation.Urls;
using Volo.Abp.VirtualFileSystem;
using Volo.Abp.Security.Claims;
using Volo.Abp.OpenIddict;
using Volo.Abp.OpenIddict.Pro.Web;
using Volo.Abp.LanguageManagement;
using CMIBills.LanguageService;
using CMIBills.LanguageService.Localization;
using Volo.Abp.TextTemplateManagement;
using Volo.Abp.TextTemplateManagement.Web;
using Volo.Abp.AuditLogging;
using Volo.Abp.AuditLogging.Web;
using CMIBills.AuditLoggingService;
using Volo.Abp.Gdpr;
using Volo.Abp.Gdpr.Web;
using CMIBills.GdprService;
using Volo.FileManagement;
using Volo.FileManagement.Web;
using CMIBills.FileManagementService;
using Volo.Saas.Tenant;
using Volo.Saas.Host;
using CMIBills.SaasService;
using Volo.Abp.LeptonXTheme.Management;
using CMIBills.IdentityService;
using CMIBills.AdministrationService;
using CMIBills.Web.HealthChecks;

namespace CMIBills.Web;

[DependsOn(
    typeof(CMIBillsPOSAuthenticationContractsModule),
    //typeof(CMIBillsNotificationContractsModule),
    //typeof(CMIBillsIntegrationContractsModule),
    typeof(CMIBillsCreancesContractsModule),
    typeof(CMIBillsThemeManagementContractsModule),
    //typeof(CMIBillsMerchantConfigurationModule),
    typeof(CMIBillsReconciliationContractsModule),
    typeof(CMIBillsMerchantConfigurationContractsModule),

    //typeof(CMIBillsPaymentContractsModule),
    typeof(AbpAccountAdminHttpApiClientModule),
    typeof(AbpAccountAdminWebModule),
    typeof(SaasTenantHttpApiClientModule),
    typeof(SaasHostHttpApiClientModule),
    typeof(SaasTenantWebModule),
    typeof(SaasHostWebModule),
    //typeof(CMIBillsSaasServiceContractsModule),
    //typeof(CMIBillsIdentityServiceContractsModule),
    //typeof(CMIBillsAdministrationServiceContractsModule),
    typeof(AbpOpenIddictProWebModule),
    typeof(AbpOpenIddictProHttpApiClientModule),
    typeof(LanguageManagementWebModule),
    typeof(LanguageManagementHttpApiClientModule),
    //typeof(CMIBillsLanguageServiceContractsModule),
    typeof(TextTemplateManagementWebModule),
    typeof(TextTemplateManagementHttpApiClientModule),
    typeof(AbpAuditLoggingWebModule),
    typeof(AbpAuditLoggingHttpApiClientModule),
    //typeof(CMIBillsAuditLoggingServiceContractsModule),
    typeof(AbpGdprWebModule),
    typeof(AbpGdprHttpApiClientModule),
    typeof(CMIBillsGdprServiceContractsModule),
    //typeof(CMIBillsFileManagementServiceContractsModule),
    typeof(FileManagementWebModule),
    typeof(FileManagementHttpApiClientModule),
    typeof(LeptonXThemeManagementWebModule),
    typeof(LeptonXThemeManagementHttpApiClientModule),
    typeof(AbpAccountPublicWebImpersonationModule),
    typeof(AbpAccountPublicWebSharedModule),
    typeof(AbpAccountPublicHttpApiClientModule),
    typeof(AbpIdentityHttpApiClientModule),
    typeof(AbpIdentityWebModule),
    typeof(AbpFeatureManagementWebModule),
    typeof(AbpCachingStackExchangeRedisModule),
    typeof(AbpEventBusRabbitMqModule),
    typeof(AbpAspNetCoreMvcClientModule),
    typeof(AbpAspNetCoreAuthenticationOpenIdConnectModule),
    typeof(AbpHttpClientWebModule),
    typeof(AbpHttpClientIdentityModelWebModule),
    typeof(AbpAutofacModule),
    typeof(AbpAspNetCoreSerilogModule),
    typeof(AbpAspNetCoreMvcUiLeptonXThemeModule),
    typeof(AbpSettingManagementHttpApiClientModule),
    typeof(AbpPermissionManagementHttpApiClientModule),
    typeof(AbpFeatureManagementHttpApiClientModule),
    typeof(AbpStudioClientAspNetCoreModule)
)]
/*[DependsOn(
typeof(CMIBillsAuthenticationContractsModule)
)]*/

public class CMIBillsWebModule : AbpModule
{
    public override void PreConfigureServices(ServiceConfigurationContext context)
    {
        PreConfigureDataAnnotations(context);
        PreConfigureHttpClient();
    }

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        // ClosedXML doesn't require license configuration

        //context.Services.AddStaticHttpClientProxies(typeof(CMIBillsAuthenticationContractsModule).Assembly);

        context.Services.AddStaticHttpClientProxies(typeof(CMIBillsPOSAuthenticationContractsModule).Assembly);

        context.Services.AddStaticHttpClientProxies(typeof(CMIBillsNotificationContractsModule).Assembly);

        context.Services.AddStaticHttpClientProxies(typeof(CMIBillsIntegrationContractsModule).Assembly);

        context.Services.AddStaticHttpClientProxies(typeof(CMIBillsCreancesContractsModule).Assembly);

        //context.Services.AddStaticHttpClientProxies(typeof(CMIBillsMerchantConfigurationContractsModule).Assembly);

        context.Services.AddStaticHttpClientProxies(typeof(CMIBillsReconciliationContractsModule).Assembly);

        context.Services.AddStaticHttpClientProxies(typeof(CMIBillsPaymentContractsModule).Assembly);

        var hostingEnvironment = context.Services.GetHostingEnvironment();
        var configuration = context.Services.GetConfiguration();
        var redis = CreateRedisConnection(configuration);

        ConfigurePII(configuration);
        ConfigureLocalization(hostingEnvironment);
        ConfigureBundling();
        ConfigureMultiTenancy();
        ConfigureDistributedCache(configuration);
        ConfigureUrls(configuration);
        ConfigureAuthentication(context, configuration);
        ConfigureAuthorization(context);
        ConfigureDataProtection(context, configuration, redis);
        ConfigureNavigation(configuration);
        ConfigureToolbar();
        ConfigureLeptonXTheme();
        ConfigureImpersonation();
        ConfigureDynamicClaims(context);
        ConfigureAutoMapper();
        //ConfigureHealthChecks(context);

        // Prepare client proxies (dynamic) for runtime injection
        context.Services.AddHttpClientProxies(
            typeof(CMIBillsMerchantConfigurationContractsModule).Assembly, remoteServiceConfigurationName: "MerchantConfiguration"
        );
        context.Services.AddHttpClientProxies(
            typeof(CMIBillsPOSAuthenticationContractsModule).Assembly, remoteServiceConfigurationName: "POSAuthentication"
        );
        context.Services.AddHttpClientProxies(
            typeof(CMIBillsThemeManagementContractsModule).Assembly, remoteServiceConfigurationName: "ThemeManagement"
        );

    }

    public override void OnApplicationInitialization(ApplicationInitializationContext context)
    {
        var app = context.GetApplicationBuilder();
        var env = context.GetEnvironment();

        /*if (!env.IsDevelopment())
        {
            app.Use((ctx, next) =>
            {
                *//* This application should act like it is always called as HTTPS.
                 * Because it will work in a HTTPS url in production,
                 * but the HTTPS is stripped out in Ingress controller.
                 *//*
                //ctx.Request.Scheme = "https";
                return next();
            });
        }*/

        if (env.IsDevelopment())
        {
            app.UseDeveloperExceptionPage();
        }

        app.UseAbpRequestLocalization();

        if (!env.IsDevelopment())
        {
            app.UseErrorPage();
        }

        app.UseForwardedHeaders(new ForwardedHeadersOptions
        {
            ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
        });

        //if (env.IsDevelopment())
        //{
        app.UseCookiePolicy(new CookiePolicyOptions
        {
            MinimumSameSitePolicy = SameSiteMode.Lax,
            Secure = CookieSecurePolicy.None
        });
        //}

        app.UseCorrelationId();
        app.UseRouting();
        app.MapAbpStaticAssets();
        app.UseAbpStudioLink();
        app.UseAbpSecurityHeaders();
        app.UseHttpMetrics();
        app.UseAuthentication();
        app.UseMultiTenancy();
        app.UseAbpSerilogEnrichers();
        app.UseDynamicClaims();
        app.UseAuthorization();
        app.UseConfiguredEndpoints(endpoints =>
        {
            endpoints.MapMetrics();
        });
    }

    private static void PreConfigureDataAnnotations(ServiceConfigurationContext context)
    {
        context.Services.PreConfigure<AbpMvcDataAnnotationsLocalizationOptions>(options =>
        {
            options.AddAssemblyResource(
                typeof(LanguageServiceResource),
                typeof(CMIBillsWebModule).Assembly
            );
        });
    }

    private void PreConfigureHttpClient()
    {
        PreConfigure<AbpHttpClientBuilderOptions>(options =>
        {
            options.ProxyClientBuildActions.Add((remoteServiceName, clientBuilder) =>
            {
                clientBuilder.AddTransientHttpErrorPolicy(policyBuilder =>
                    policyBuilder.WaitAndRetryAsync(
                        4,
                        i => TimeSpan.FromSeconds(Math.Pow(2, i))
                    )
                );
            });
        });
    }

    private ConnectionMultiplexer CreateRedisConnection(IConfiguration configuration)
    {
        return ConnectionMultiplexer.Connect(configuration["Redis:Configuration"]);
    }

    private void ConfigureHealthChecks(ServiceConfigurationContext context)
    {
        context.Services.AddWebHealthChecks();
    }

    private void ConfigurePII(IConfiguration configuration)
    {
        if (configuration.GetValue<bool>(configuration["App:EnablePII"]))
        {
            Microsoft.IdentityModel.Logging.IdentityModelEventSource.ShowPII = true;
            Microsoft.IdentityModel.Logging.IdentityModelEventSource.LogCompleteSecurityArtifact = true;
        }
    }

    private void ConfigureLocalization(IWebHostEnvironment hostingEnvironment)
    {
        Configure<AbpVirtualFileSystemOptions>(options =>
        {
            options.FileSets.AddEmbedded<CMIBillsWebModule>();
        });

        // Contribute web-only localization keys (e.g. ActorPaymentMode.AuthRequirement
        // label + PaymentAuthRequirement enum display names) to the Payment resource.
        Configure<AbpLocalizationOptions>(options =>
        {
            if (options.Resources.ContainsKey(typeof(PaymentResource).FullName!))
            {
                options.Resources
                    .Get<PaymentResource>()
                    .AddVirtualJson("/Localization/PaymentWeb");
            }
            else
            {
                options.Resources
                    .Add<PaymentResource>("en")
                    .AddBaseTypes(typeof(AbpValidationResource), typeof(AbpUiResource))
                    .AddVirtualJson("/Localization/PaymentWeb");
            }
        });

        if (hostingEnvironment.IsDevelopment())
        {
            Configure<AbpVirtualFileSystemOptions>(options =>
            {
                options.FileSets.ReplaceEmbeddedByPhysical<CMIBillsWebModule>(hostingEnvironment.ContentRootPath);
                options.FileSets.ReplaceEmbeddedByPhysical<CMIBillsLanguageServiceContractsModule>(
                    Path.Combine(
                        hostingEnvironment.ContentRootPath,
                        string.Format(
                            "..{0}..{0}..{0}services{0}language{0}CMIBills.LanguageService.Contracts",
                            Path.DirectorySeparatorChar
                        )
                    )
                );
            });
        }

    }

    private void ConfigureBundling()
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

    private void ConfigureDistributedCache(IConfiguration configuration)
    {
        Configure<AbpDistributedCacheOptions>(options =>
        {
            options.KeyPrefix = configuration["AbpDistributedCache:KeyPrefix"]!;
        });
    }

    private void ConfigureUrls(IConfiguration configuration)
    {
        Configure<AppUrlOptions>(options =>
        {
            options.Applications["MVC"].RootUrl = configuration["App:SelfUrl"];
        });

        Configure<AbpAccountLinkUserOptions>(options =>
        {
            options.LoginUrl = configuration["AuthServer:Authority"];
        });
    }

    private void ConfigureAuthentication(ServiceConfigurationContext context, IConfiguration configuration)
    {
        context.Services.AddAuthentication(options =>
            {
                options.DefaultScheme = "Cookies";
                options.DefaultChallengeScheme = "oidc";
            })
            .AddCookie("Cookies", options =>
            {
                options.ExpireTimeSpan = TimeSpan.FromDays(365);
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.Cookie.SecurePolicy = CookieSecurePolicy.None;
            })
            .AddAbpOpenIdConnect("oidc", options =>
            {
                options.Authority = configuration["AuthServer:Authority"];
                options.RequireHttpsMetadata = configuration.GetValue<bool>(configuration["AuthServer:RequireHttpsMetadata"]);
                options.ResponseType = OpenIdConnectResponseType.Code;
                options.ResponseMode = "query";
                options.UsePkce = true;
                options.CallbackPath = "/signin-oidc";

                options.ClientId = configuration["AuthServer:ClientId"];
                options.ClientSecret = configuration["AuthServer:ClientSecret"];

                options.SaveTokens = true;
                options.GetClaimsFromUserInfoEndpoint = true;

                options.TokenValidationParameters.ValidIssuers = new[]
                {
                    configuration["AuthServer:Authority"].EnsureEndsWith('/'),
                    configuration["AuthServer:MetaAddress"].EnsureEndsWith('/')
                };

                options.CorrelationCookie.SameSite = SameSiteMode.Lax;
                options.CorrelationCookie.SecurePolicy = CookieSecurePolicy.None;
                options.NonceCookie.SameSite = SameSiteMode.Lax;
                options.NonceCookie.SecurePolicy = CookieSecurePolicy.None;

                options.Scope.Add("roles");
                options.Scope.Add("email");
                options.Scope.Add("phone");
                options.Scope.Add("AuthServer");
                options.Scope.Add("IdentityService");
                options.Scope.Add("AdministrationService");
                options.Scope.Add("Authentication");
                options.Scope.Add("POSAuthentication");
                options.Scope.Add("Notification");
                options.Scope.Add("Integration");
                options.Scope.Add("Creances");
                options.Scope.Add("MerchantConfiguration");
                options.Scope.Add("Reconciliation");
                options.Scope.Add("Payment");
                options.Scope.Add("ThemeManagement"); // F-59: request theme audience
                options.Scope.Add("SaasService");
                options.Scope.Add("AuditLoggingService");
                options.Scope.Add("GdprService");
                options.Scope.Add("FileManagementService");
                options.Scope.Add("LanguageService");
            });

        if (Convert.ToBoolean(configuration["AuthServer:IsOnK8s"]))
        {
            context.Services.Configure<OpenIdConnectOptions>("oidc", options =>
            {
                options.MetadataAddress = configuration["AuthServer:MetaAddress"].EnsureEndsWith('/') + ".well-known/openid-configuration";

                var previousOnRedirectToIdentityProvider = options.Events.OnRedirectToIdentityProvider;
                options.Events.OnRedirectToIdentityProvider = async ctx =>
                {
                    // Intercept the redirection so the browser navigates to the right URL in your host
                    ctx.ProtocolMessage.IssuerAddress = configuration["AuthServer:Authority"].EnsureEndsWith('/') + "connect/authorize";
                    if (previousOnRedirectToIdentityProvider != null)
                    {
                        await previousOnRedirectToIdentityProvider(ctx);
                    }
                };
                var previousOnRedirectToIdentityProviderForSignOut = options.Events.OnRedirectToIdentityProviderForSignOut;
                options.Events.OnRedirectToIdentityProviderForSignOut = async ctx =>
                {
                    // Intercept the redirection for signout so the browser navigates to the right URL in your host
                    ctx.ProtocolMessage.IssuerAddress = configuration["AuthServer:Authority"].EnsureEndsWith('/') + "connect/logout";
                    if (previousOnRedirectToIdentityProviderForSignOut != null)
                    {
                        await previousOnRedirectToIdentityProviderForSignOut(ctx);
                    }
                };
            });
        }
    }

    private static void ConfigureDataProtection(ServiceConfigurationContext context, IConfiguration configuration, ConnectionMultiplexer redis)
    {
        context.Services
            .AddDataProtection()
            .SetApplicationName(configuration["DataProtection:ApplicationName"]!)
            .PersistKeysToStackExchangeRedis(redis, configuration["DataProtection:Keys"]);
    }

    private void ConfigureNavigation(IConfiguration configuration)
    {
        Configure<AbpNavigationOptions>(options =>
        {
            options.MenuContributors.Add(new CMIBillsMenuContributor(configuration));
        });
    }

    private void ConfigureToolbar()
    {
        Configure<AbpToolbarOptions>(options =>
        {
            options.Contributors.Add(new CMIBillsToolbarContributor());
        });
    }

    private void ConfigureLeptonXTheme()
    {
        Configure<LeptonXThemeOptions>(options =>
        {
            options.DefaultStyle = LeptonXStyleNames.System;
        });

        Configure<LeptonXThemeMvcOptions>(options =>
        {
            options.ApplicationLayout = LeptonXMvcLayouts.SideMenu;
        });
    }

    private void ConfigureImpersonation()
    {
        Configure<AbpSaasHostWebOptions>(options =>
        {
            options.EnableTenantImpersonation = true;
        });

        Configure<AbpIdentityWebOptions>(options =>
        {
            options.EnableUserImpersonation = true;
        });
    }

    private void ConfigureDynamicClaims(ServiceConfigurationContext context)
    {
        context.Services.Configure<AbpClaimsPrincipalFactoryOptions>(options =>
        {
            options.IsDynamicClaimsEnabled = true;
        });
    }

    private void ConfigureAutoMapper()
    {
        Configure<AbpAutoMapperOptions>(options =>
        {
            options.AddMaps<CMIBillsWebModule>(validate: true);
        });
    }

    private void ConfigureAuthorization(ServiceConfigurationContext context)
    {
        context.Services.AddAuthorization(options =>
        {
            // Payment permissions
            options.AddPolicy(PaymentPermissions.Payments.Default, policy => policy.RequireAuthenticatedUser());
            options.AddPolicy(PaymentPermissions.Payments.Create, policy => policy.RequireAuthenticatedUser());
            options.AddPolicy(PaymentPermissions.Payments.Edit, policy => policy.RequireAuthenticatedUser());
            options.AddPolicy(PaymentPermissions.Payments.Delete, policy => policy.RequireAuthenticatedUser());

            // PaymentMethods permissions
            options.AddPolicy(PaymentPermissions.PaymentMethods.Default, policy => policy.RequireAuthenticatedUser());
            options.AddPolicy(PaymentPermissions.PaymentMethods.Create, policy => policy.RequireAuthenticatedUser());
            options.AddPolicy(PaymentPermissions.PaymentMethods.Edit, policy => policy.RequireAuthenticatedUser());
            options.AddPolicy(PaymentPermissions.PaymentMethods.Delete, policy => policy.RequireAuthenticatedUser());

            // Receipts permissions
            options.AddPolicy(PaymentPermissions.Receipts.Default, policy => policy.RequireAuthenticatedUser());
            options.AddPolicy(PaymentPermissions.Receipts.Create, policy => policy.RequireAuthenticatedUser());
            options.AddPolicy(PaymentPermissions.Receipts.Edit, policy => policy.RequireAuthenticatedUser());
            options.AddPolicy(PaymentPermissions.Receipts.Delete, policy => policy.RequireAuthenticatedUser());

            // ActorPaymentMethods permissions
            options.AddPolicy(PaymentPermissions.ActorPaymentMethods.Default, policy => policy.RequireAuthenticatedUser());
            options.AddPolicy(PaymentPermissions.ActorPaymentMethods.Create, policy => policy.RequireAuthenticatedUser());
            options.AddPolicy(PaymentPermissions.ActorPaymentMethods.Edit, policy => policy.RequireAuthenticatedUser());
            options.AddPolicy(PaymentPermissions.ActorPaymentMethods.Delete, policy => policy.RequireAuthenticatedUser());

            // ThemeManagement permissions
            options.AddPolicy(ThemeManagementPermissions.CreditorThemes.Default, policy => policy.RequireAuthenticatedUser());
            options.AddPolicy(ThemeManagementPermissions.CreditorThemes.Create, policy => policy.RequireAuthenticatedUser());
            options.AddPolicy(ThemeManagementPermissions.CreditorThemes.Edit, policy => policy.RequireAuthenticatedUser());
            options.AddPolicy(ThemeManagementPermissions.CreditorThemes.Delete, policy => policy.RequireAuthenticatedUser());
        });
    }
}