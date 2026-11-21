using Microsoft.Extensions.Options;
using OpenIddict.Abstractions;
using OpenIddict.Core;
using Volo.Abp;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;
using Volo.Abp.OpenIddict.Applications;
using Volo.Abp.OpenIddict.Scopes;
using Volo.Abp.PermissionManagement;
using Volo.Abp.Uow;

namespace CMIBills.IdentityService.Data;

public class OpenIddictDataSeeder : ITransientDependency
{
    private readonly IConfiguration _configuration;
    private readonly ICurrentTenant _currentTenant;
    private readonly IAbpApplicationManager _applicationManager;
    private readonly IOpenIddictScopeManager _scopeManager;
    private readonly IPermissionDataSeeder _permissionDataSeeder;
    private readonly IOpenIddictApplicationRepository _applicationRepository;
    private readonly IOpenIddictScopeRepository _scopeRepository;
    private readonly OpenIddictCoreOptions _openIddictCoreOptions;

    public OpenIddictDataSeeder(
        IConfiguration configuration,
        ICurrentTenant currentTenant,
        IAbpApplicationManager applicationManager,
        IOpenIddictScopeManager scopeManager,
        IPermissionDataSeeder permissionDataSeeder,
        IOpenIddictApplicationRepository applicationRepository,
        IOpenIddictScopeRepository scopeRepository,
        IOptions<OpenIddictCoreOptions> openIddictCoreOptions)
    {
        _configuration = configuration;
        _currentTenant = currentTenant;
        _applicationManager = applicationManager;
        _scopeManager = scopeManager;
        _permissionDataSeeder = permissionDataSeeder;
        _applicationRepository = applicationRepository;
        _scopeRepository = scopeRepository;
        _openIddictCoreOptions = openIddictCoreOptions.Value;
    }

    [UnitOfWork(isTransactional: true)]
    public virtual async Task SeedAsync()
    {
        using (_currentTenant.Change(null))
        {
            var oldCacheValue = _openIddictCoreOptions.DisableEntityCaching;
            _openIddictCoreOptions.DisableEntityCaching = true;
            try
            {
                await CreateApiScopesAsync();
                await CreateClientsAsync();
                await CreateSwaggerClientsAsync();
                await CreateCMIBillsAppClientAsync();
            }
            finally
            {
                _openIddictCoreOptions.DisableEntityCaching = oldCacheValue;
            }
        }
    }

    private async Task CreateApiScopesAsync()
    {
        await CreateScopesAsync("AuthServer");
        await CreateScopesAsync("IdentityService");
        await CreateScopesAsync("AdministrationService");
        await CreateScopesAsync("Authentication");
        await CreateScopesAsync("POSAuthentication");
        await CreateScopesAsync("Notification");
        await CreateScopesAsync("Integration");
        await CreateScopesAsync("Creances");
        await CreateScopesAsync("MerchantConfiguration");
        await CreateScopesAsync("Reconciliation");
        await CreateScopesAsync("Payment");
        await CreateScopesAsync("SaasService");
        await CreateScopesAsync("AuditLoggingService");
        await CreateScopesAsync("GdprService");
        await CreateScopesAsync("FileManagementService");
        await CreateScopesAsync("LanguageService");
        await CreateScopesAsync("CmiPayment");
        await CreateScopesAsync("ThemeManagement"); // F-59: theme audience scope (aud=ThemeManagement)
    }

    private async Task CreateSwaggerClientsAsync()
    {
        await CreateSwaggerClientAsync("SwaggerTestUI", new[]
        {
            "AuthServer",
            "IdentityService",
            "SaasService",
            "AuditLoggingService",
            "GdprService",
            "FileManagementService",
            "LanguageService",
            "AdministrationService",
            "Authentication",
            "POSAuthentication",
            "Notification",
            "Integration",
            "Creances",
            "MerchantConfiguration",
            "Reconciliation",
            "Payment",
            "CmiPayment",
            "ThemeManagement"
        });
    }

    private async Task CreateSwaggerClientAsync(string clientId, string[] scopes)
    {
        var commonScopes = new List<string>
        {
            OpenIddictConstants.Permissions.Scopes.Address,
            OpenIddictConstants.Permissions.Scopes.Email,
            OpenIddictConstants.Permissions.Scopes.Phone,
            OpenIddictConstants.Permissions.Scopes.Profile,
            OpenIddictConstants.Permissions.Scopes.Roles
        };

        // Swagger Client
        //TODO: Ensure that all root urls are configured in the appsettings.json file properly
        var webGatewaySwaggerRootUrl = _configuration["OpenIddict:Applications:WebGateway:RootUrl"]?.TrimEnd('/');
        var webGatewaySwaggerLocalUrl = _configuration["OpenIddict:Applications:WebGateway:LocalUrl"]?.TrimEnd('/');
        var publicGatewaySwaggerRootUrl = _configuration["OpenIddict:Applications:PublicGateway:RootUrl"]?.TrimEnd('/');
        var publicGatewaySwaggerLocalUrl = _configuration["OpenIddict:Applications:PublicGateway:LocalUrl"]?.TrimEnd('/');
        var authServerRootUrl = _configuration["OpenIddict:Resources:AuthServer:RootUrl"]?.TrimEnd('/');
        var authServerLocalUrl = _configuration["OpenIddict:Resources:AuthServer:LocalUrl"]?.TrimEnd('/');
        var identityServiceRootUrl = _configuration["OpenIddict:Resources:IdentityService:RootUrl"]?.TrimEnd('/');
        var identityServiceLocalUrl = _configuration["OpenIddict:Resources:IdentityService:LocalUrl"]?.TrimEnd('/');
        var administrationServiceRootUrl = _configuration["OpenIddict:Resources:AdministrationService:RootUrl"]?.TrimEnd('/');
        var administrationServiceLocalUrl = _configuration["OpenIddict:Resources:AdministrationService:LocalUrl"]?.TrimEnd('/');
        var saasServiceServiceRootUrl = _configuration["OpenIddict:Resources:SaasService:RootUrl"]?.TrimEnd('/');
        var saasServiceServiceLocalUrl = _configuration["OpenIddict:Resources:SaasService:LocalUrl"]?.TrimEnd('/');
        var auditLoggingServiceServiceRootUrl = _configuration["OpenIddict:Resources:AuditLoggingService:RootUrl"]?.TrimEnd('/');
        var auditLoggingServiceServiceLocalUrl = _configuration["OpenIddict:Resources:AuditLoggingService:LocalUrl"]?.TrimEnd('/');
        var gdprServiceServiceRootUrl = _configuration["OpenIddict:Resources:GdprService:RootUrl"]?.TrimEnd('/');
        var gdprServiceServiceLocalUrl = _configuration["OpenIddict:Resources:GdprService:LocalUrl"]?.TrimEnd('/');
        var languageServiceServiceRootUrl = _configuration["OpenIddict:Resources:LanguageService:RootUrl"]?.TrimEnd('/');
        var languageServiceServiceLocalUrl = _configuration["OpenIddict:Resources:LanguageService:LocalUrl"]?.TrimEnd('/');
        var fileManagementServiceServiceRootUrl = _configuration["OpenIddict:Resources:FileManagementService:RootUrl"]?.TrimEnd('/');
        var fileManagementServiceServiceLocalUrl = _configuration["OpenIddict:Resources:FileManagementService:LocalUrl"]?.TrimEnd('/');

        var redirectUris = new List<string>();
        void AddUri(string? url) { if (!string.IsNullOrWhiteSpace(url)) redirectUris.Add($"{url}/swagger/oauth2-redirect.html"); }
        AddUri(webGatewaySwaggerRootUrl); AddUri(webGatewaySwaggerLocalUrl);
        AddUri(publicGatewaySwaggerRootUrl); AddUri(publicGatewaySwaggerLocalUrl);
        AddUri(authServerRootUrl); AddUri(authServerLocalUrl);
        AddUri(identityServiceRootUrl); AddUri(identityServiceLocalUrl);
        AddUri(saasServiceServiceRootUrl); AddUri(saasServiceServiceLocalUrl);
        AddUri(auditLoggingServiceServiceRootUrl); AddUri(auditLoggingServiceServiceLocalUrl);
        AddUri(gdprServiceServiceRootUrl); AddUri(gdprServiceServiceLocalUrl);
        AddUri(languageServiceServiceRootUrl); AddUri(languageServiceServiceLocalUrl);
        AddUri(fileManagementServiceServiceRootUrl); AddUri(fileManagementServiceServiceLocalUrl);
        AddUri(administrationServiceRootUrl); AddUri(administrationServiceLocalUrl);
        AddUri(_configuration["OpenIddict:Resources:Authentication:RootUrl"]?.TrimEnd('/'));
        AddUri(_configuration["OpenIddict:Resources:Authentication:LocalUrl"]?.TrimEnd('/'));
        AddUri(_configuration["OpenIddict:Resources:POSAuthentication:RootUrl"]?.TrimEnd('/'));
        AddUri(_configuration["OpenIddict:Resources:POSAuthentication:LocalUrl"]?.TrimEnd('/'));
        AddUri(_configuration["OpenIddict:Resources:Notification:RootUrl"]?.TrimEnd('/'));
        AddUri(_configuration["OpenIddict:Resources:Notification:LocalUrl"]?.TrimEnd('/'));
        AddUri(_configuration["OpenIddict:Resources:Integration:RootUrl"]?.TrimEnd('/'));
        AddUri(_configuration["OpenIddict:Resources:Integration:LocalUrl"]?.TrimEnd('/'));
        AddUri(_configuration["OpenIddict:Resources:Creances:RootUrl"]?.TrimEnd('/'));
        AddUri(_configuration["OpenIddict:Resources:Creances:LocalUrl"]?.TrimEnd('/'));
        AddUri(_configuration["OpenIddict:Resources:MerchantConfiguration:RootUrl"]?.TrimEnd('/'));
        AddUri(_configuration["OpenIddict:Resources:MerchantConfiguration:LocalUrl"]?.TrimEnd('/'));
        AddUri(_configuration["OpenIddict:Resources:Reconciliation:RootUrl"]?.TrimEnd('/'));
        AddUri(_configuration["OpenIddict:Resources:Reconciliation:LocalUrl"]?.TrimEnd('/'));
        AddUri(_configuration["OpenIddict:Resources:Payment:RootUrl"]?.TrimEnd('/'));
        AddUri(_configuration["OpenIddict:Resources:Payment:LocalUrl"]?.TrimEnd('/'));

        // Prefer remote for clientUri, fallback to local
        var clientUri = !string.IsNullOrWhiteSpace(webGatewaySwaggerRootUrl) ? webGatewaySwaggerRootUrl : webGatewaySwaggerLocalUrl;

        await CreateOrUpdateApplicationAsync(
            applicationType: OpenIddictConstants.ApplicationTypes.Web,
            name: clientId,
            type: OpenIddictConstants.ClientTypes.Public,
            consentType: OpenIddictConstants.ConsentTypes.Implicit,
            displayName: "Swagger Test Client",
            secret: null,
            grantTypes: new List<string>
            {
                OpenIddictConstants.GrantTypes.AuthorizationCode,
            },
            scopes: commonScopes.Union(scopes).ToList(),
            redirectUris: redirectUris,
            clientUri: clientUri,
            logoUri: "/images/clients/swagger.svg"
        );
    }

    private async Task CreateCMIBillsAppClientAsync()
    {
        var commonScopes = new List<string>
    {
        OpenIddictConstants.Permissions.Scopes.Address,
        OpenIddictConstants.Permissions.Scopes.Email,
        OpenIddictConstants.Permissions.Scopes.Phone,
        OpenIddictConstants.Permissions.Scopes.Profile,
        OpenIddictConstants.Permissions.Scopes.Roles
    };

        var cmiScopes = new[]
        {
        "AuthServer",
            "IdentityService",
            "SaasService",
            "AuditLoggingService",
            "GdprService",
            "FileManagementService",
            "LanguageService",
            "AdministrationService",
            "Authentication",
            "POSAuthentication",
            "Notification",
            "Integration",
            "Creances",
            "MerchantConfiguration",
            "Reconciliation",
            "Payment",
            "CmiPayment",
            "ThemeManagement"
       };

        // Optionally read root URLs from configuration
        var rootUrl = _configuration["OpenIddict:Applications:CMIBillsApp:RootUrl"]?.TrimEnd('/');
        var localUrl = _configuration["OpenIddict:Applications:CMIBillsApp:LocalUrl"]?.TrimEnd('/');
        var redirectUris = new List<string>();
        if (!string.IsNullOrWhiteSpace(rootUrl)) redirectUris.Add($"{rootUrl}/signin-oidc");
        if (!string.IsNullOrWhiteSpace(localUrl)) redirectUris.Add($"{localUrl}/signin-oidc");

        await CreateOrUpdateApplicationAsync(
            applicationType: OpenIddictConstants.ApplicationTypes.Native,
            name: "CMIBills_App",
            type: OpenIddictConstants.ClientTypes.Confidential,
            consentType: OpenIddictConstants.ConsentTypes.Explicit,
            displayName: "CMIBills Terminal App",
            secret: _configuration["OpenIddict:Applications:CMIBillsApp:ClientSecret"] ?? "ChangeThisSecret!",
            grantTypes: new List<string>
            {
            OpenIddictConstants.GrantTypes.Password,
            OpenIddictConstants.GrantTypes.ClientCredentials,
            OpenIddictConstants.GrantTypes.RefreshToken
            },
            scopes: commonScopes.Union(cmiScopes).ToList(),
            redirectUris: redirectUris,
            postLogoutRedirectUris: null,
            clientUri: rootUrl ?? localUrl,
            logoUri: "/images/clients/cmi-terminal.svg"
        );
    }


    private async Task CreateScopesAsync(string name)
    {
        if (await _scopeRepository.FindByNameAsync(name) == null)
        {
            await _scopeManager.CreateAsync(new OpenIddictScopeDescriptor
            {
                Name = name,
                DisplayName = name + " API",
                Resources =
                {
                    name
                }
            });
        }
    }

    private async Task CreateClientsAsync()
    {
        var commonScopes = new List<string>
        {
            OpenIddictConstants.Permissions.Scopes.Address,
            OpenIddictConstants.Permissions.Scopes.Email,
            OpenIddictConstants.Permissions.Scopes.Phone,
            OpenIddictConstants.Permissions.Scopes.Profile,
            OpenIddictConstants.Permissions.Scopes.Roles
        };

        //Web Client
        var webClientRootUrl = _configuration["OpenIddict:Applications:Web:RootUrl"]?.EnsureEndsWith('/');
        var webClientLocalUrl = _configuration["OpenIddict:Applications:Web:LocalUrl"]?.EnsureEndsWith('/');
        var webRedirectUris = new List<string>();
        var webPostLogoutRedirectUris = new List<string>();
        if (!string.IsNullOrWhiteSpace(webClientRootUrl))
        {
            webRedirectUris.Add($"{webClientRootUrl}signin-oidc");
            webPostLogoutRedirectUris.Add($"{webClientRootUrl}signout-callback-oidc");
        }
        if (!string.IsNullOrWhiteSpace(webClientLocalUrl))
        {
            webRedirectUris.Add($"{webClientLocalUrl}signin-oidc");
            webPostLogoutRedirectUris.Add($"{webClientLocalUrl}signout-callback-oidc");
        }
        var webClientUri = !string.IsNullOrWhiteSpace(webClientRootUrl) ? webClientRootUrl : webClientLocalUrl;
        await CreateOrUpdateApplicationAsync(
            applicationType: OpenIddictConstants.ApplicationTypes.Web,
            name: "Web",
            type: OpenIddictConstants.ClientTypes.Confidential,
            consentType: OpenIddictConstants.ConsentTypes.Implicit,
            displayName: "Web Client",
            secret: "1q2w3e*",
            grantTypes: new List<string> //Hybrid flow
            {
                OpenIddictConstants.GrantTypes.AuthorizationCode,
                OpenIddictConstants.GrantTypes.Implicit
            },
            scopes: commonScopes.Union(new[]
            {
                "AuthServer",
                "IdentityService",
                "SaasService",
                "AuditLoggingService",
                "GdprService",
                "LanguageService",
                "FileManagementService",
                "AdministrationService",
                "Authentication",
                "POSAuthentication",
                "Notification",
                "Integration",
                "Creances",
                "MerchantConfiguration",
                "Reconciliation",
                "Payment",
                "ThemeManagement"
            }).ToList(),
            redirectUris: webRedirectUris,
            postLogoutRedirectUris: webPostLogoutRedirectUris,
            clientUri: webClientUri,
            logoUri: "/images/clients/aspnetcore.svg"
        );


        // ---------------------------------------------------------------------------------------------
        // Back-office CMI BILLS (dépôt BackOffice) — React + Vite, servi sur le port 4200.
        //
        // PUBLIC, sans secret, et c'est le point de la chose. Le back-office tournait jusqu'ici sur le
        // client "Web", qui est confidentiel : son secret devait donc être embarqué dans le bundle du
        // navigateur, où n'importe quel utilisateur de la page peut le lire. Un secret lisible n'est pas
        // un secret, et le déclarer confidentiel ne fait qu'en donner l'illusion.
        //
        // Aucun changement côté front n'est nécessaire : il implémente déjà PKCE (code_challenge S256 +
        // code_verifier) et n'envoie client_secret que s'il en a un — `if (config.clientSecret)`. Laisser
        // VITE_AUTH_CLIENT_SECRET vide suffit, et PKCE remplace le secret comme preuve de possession.
        //
        // Les URI de redirection ciblent /auth/callback (la route du routeur React), pas /signin-oidc :
        // ce n'est pas une application MVC. Deux origines sont déclarées — le poste du développeur et le
        // .132 — parce que les deux servent le même bundle sur le même port et que c'est le CORS de la
        // passerelle qui fixe ce port à 4200.
        var backOfficeRootUrl  = _configuration["OpenIddict:Applications:BackOffice:RootUrl"]?.TrimEnd('/')
                                 ?? "http://192.168.88.132:4200";
        var backOfficeLocalUrl = _configuration["OpenIddict:Applications:BackOffice:LocalUrl"]?.TrimEnd('/')
                                 ?? "http://localhost:4200";

        var backOfficeRedirectUris = new List<string>();
        var backOfficePostLogoutUris = new List<string>();
        foreach (var origin in new[] { backOfficeRootUrl, backOfficeLocalUrl })
        {
            if (string.IsNullOrWhiteSpace(origin)) continue;
            if (backOfficeRedirectUris.Contains($"{origin}/auth/callback")) continue;
            backOfficeRedirectUris.Add($"{origin}/auth/callback");
            backOfficePostLogoutUris.Add(origin);
        }

        await CreateOrUpdateApplicationAsync(
            applicationType: OpenIddictConstants.ApplicationTypes.Web,
            name: "CMIBills_BackOffice",
            type: OpenIddictConstants.ClientTypes.Public,
            consentType: OpenIddictConstants.ConsentTypes.Implicit,
            displayName: "CMI BILLS Back-Office",
            secret: null,
            grantTypes: new List<string>
            {
                OpenIddictConstants.GrantTypes.AuthorizationCode,
                OpenIddictConstants.GrantTypes.RefreshToken,
                // Le front garde un chemin mot de passe en repli (LoginPage) en plus du parcours par
                // redirection. Déclaré pour ne pas casser ce repli ; à retirer dès que le parcours par
                // redirection est le seul utilisé — un grant mot de passe sur un client public est ce
                // que OAuth 2.1 supprime, et pour de bonnes raisons.
                OpenIddictConstants.GrantTypes.Password
            },
            scopes: commonScopes.Union(new[]
            {
                "AuthServer",
                "IdentityService",
                "AdministrationService",
                "AuditLoggingService",
                "LanguageService",
                "FileManagementService",
                "SaasService",
                "Authentication",
                "POSAuthentication",
                "MerchantConfiguration",
                "Payment",
                "Creances",
                "Reconciliation",
                "Notification",
                "ThemeManagement"
            }).ToList(),
            redirectUris: backOfficeRedirectUris,
            postLogoutRedirectUris: backOfficePostLogoutUris,
            clientUri: backOfficeRootUrl,
            logoUri: "/images/clients/aspnetcore.svg"
        );

        //Web-Public Client
        var webPublicClientRootUrl = _configuration["OpenIddict:Applications:WebPublic:RootUrl"]?.EnsureEndsWith('/');
        var webPublicClientLocalUrl = _configuration["OpenIddict:Applications:WebPublic:LocalUrl"]?.EnsureEndsWith('/');
        var webPublicRedirectUris = new List<string>();
        var webPublicPostLogoutRedirectUris = new List<string>();
        if (!string.IsNullOrWhiteSpace(webPublicClientRootUrl))
        {
            webPublicRedirectUris.Add($"{webPublicClientRootUrl}signin-oidc");
            webPublicPostLogoutRedirectUris.Add($"{webPublicClientRootUrl}signout-callback-oidc");
        }
        if (!string.IsNullOrWhiteSpace(webPublicClientLocalUrl))
        {
            webPublicRedirectUris.Add($"{webPublicClientLocalUrl}signin-oidc");
            webPublicPostLogoutRedirectUris.Add($"{webPublicClientLocalUrl}signout-callback-oidc");
        }
        var webPublicClientUri = !string.IsNullOrWhiteSpace(webPublicClientRootUrl) ? webPublicClientRootUrl : webPublicClientLocalUrl;
        await CreateOrUpdateApplicationAsync(
            applicationType: OpenIddictConstants.ApplicationTypes.Web,
            name: "WebPublic",
            type: OpenIddictConstants.ClientTypes.Confidential,
            consentType: OpenIddictConstants.ConsentTypes.Implicit,
            displayName: "Public Web Client",
            secret: "1q2w3e*",
            grantTypes: new List<string> //Hybrid flow
            {
                OpenIddictConstants.GrantTypes.AuthorizationCode,
                OpenIddictConstants.GrantTypes.Implicit
            },
            scopes: commonScopes.Union(new[]
            {
                "AuthServer",
                "AdministrationService",
                "Authentication",
                "POSAuthentication",
                "Notification",
                "Integration",
                "Creances",
                "MerchantConfiguration",
                "Reconciliation",
                "Payment"
            }).ToList(),
            redirectUris: webPublicRedirectUris,
            postLogoutRedirectUris: webPublicPostLogoutRedirectUris,
            clientUri: webPublicClientUri,
            logoUri: "/images/clients/aspnetcore.svg"
        );

        // CmiAgregateurGateway Client (Server-to-Server)
        var cmiAgregateurGatewayClientId = _configuration["OpenIddict:Applications:CmiAgregateurGateway:ClientId"] ?? "CmiAgregateurGateway";
        var cmiAgregateurGatewayClientSecret = _configuration["OpenIddict:Applications:CmiAgregateurGateway:ClientSecret"];
        var paymentRootUrl = _configuration["OpenIddict:Resources:Payment:RootUrl"]?.TrimEnd('/');
        var paymentLocalUrl = _configuration["OpenIddict:Resources:Payment:LocalUrl"]?.TrimEnd('/');
        var webGatewayRootUrl = _configuration["OpenIddict:Applications:WebGateway:RootUrl"]?.TrimEnd('/');
        var webGatewayLocalUrl = _configuration["OpenIddict:Applications:WebGateway:LocalUrl"]?.TrimEnd('/');
        var publicGatewayRootUrl = _configuration["OpenIddict:Applications:PublicGateway:RootUrl"]?.TrimEnd('/');
        var publicGatewayLocalUrl = _configuration["OpenIddict:Applications:PublicGateway:LocalUrl"]?.TrimEnd('/');
        var cmiRedirectUris = new List<string>();
        void AddCmiUri(string? url) { if (!string.IsNullOrWhiteSpace(url)) cmiRedirectUris.Add($"{url}/swagger/oauth2-redirect.html"); }
        AddCmiUri(paymentRootUrl); AddCmiUri(paymentLocalUrl);
        AddCmiUri(webGatewayRootUrl); AddCmiUri(webGatewayLocalUrl);
        AddCmiUri(publicGatewayRootUrl); AddCmiUri(publicGatewayLocalUrl);
        await CreateOrUpdateApplicationAsync(
            applicationType: OpenIddictConstants.ApplicationTypes.Native,
            name: cmiAgregateurGatewayClientId,
            type: OpenIddictConstants.ClientTypes.Confidential,
            consentType: OpenIddictConstants.ConsentTypes.Explicit,
            displayName: "CMI Agregateur Gateway",
            secret: cmiAgregateurGatewayClientSecret, // Change to a secure value
            grantTypes: new List<string>
            {
                OpenIddictConstants.GrantTypes.ClientCredentials
            },
            scopes: commonScopes.Union(new[]
            {
                "CmiPayment"
            }).ToList(),
            redirectUris: cmiRedirectUris,
            postLogoutRedirectUris: null,
            clientUri: null,
            logoUri: "/images/clients/server.svg"
        );
    }

    private async Task CreateOrUpdateApplicationAsync(
        string applicationType,
        string name,
        string type,
        string consentType,
        string displayName,
        string? secret,
        List<string> grantTypes,
        List<string> scopes,
        List<string>? redirectUris = null,
        List<string>? postLogoutRedirectUris = null,
        List<string>? permissions = null,
        string? clientUri = null,
        string? logoUri = null)
    {
        Check.NotNullOrWhiteSpace(name, nameof(name));

        if (!string.IsNullOrEmpty(secret) && string.Equals(type, OpenIddictConstants.ClientTypes.Public, StringComparison.OrdinalIgnoreCase))
        {
            throw new ApplicationException("No client secret can be set for public applications");
        }

        if (string.IsNullOrEmpty(secret) && string.Equals(type, OpenIddictConstants.ClientTypes.Confidential, StringComparison.OrdinalIgnoreCase))
        {
            throw new ApplicationException("Client secret is required for confidential applications");
        }

        Check.NotNullOrEmpty(grantTypes, nameof(grantTypes));
        Check.NotNullOrEmpty(scopes, nameof(scopes));

        var application = new AbpApplicationDescriptor
        {
            ApplicationType = applicationType,
            ClientId = name,
            ClientType = type,
            ClientSecret = secret,
            ConsentType = consentType,
            DisplayName = displayName,
            ClientUri = clientUri,
            LogoUri = logoUri
        };

        if (new[] { OpenIddictConstants.GrantTypes.AuthorizationCode, OpenIddictConstants.GrantTypes.Implicit }.All(grantTypes.Contains))
        {
            application.Permissions.Add(OpenIddictConstants.Permissions.ResponseTypes.CodeIdToken);

            if (string.Equals(type, OpenIddictConstants.ClientTypes.Public, StringComparison.OrdinalIgnoreCase))
            {
                application.Permissions.Add(OpenIddictConstants.Permissions.ResponseTypes.CodeIdTokenToken);
                application.Permissions.Add(OpenIddictConstants.Permissions.ResponseTypes.CodeToken);
            }
        }

        if (!redirectUris.IsNullOrEmpty() || !postLogoutRedirectUris.IsNullOrEmpty())
        {
            application.Permissions.Add(OpenIddictConstants.Permissions.Endpoints.EndSession);
        }

        var buildInGrantTypes = new[]
        {
            OpenIddictConstants.GrantTypes.Implicit,
            OpenIddictConstants.GrantTypes.Password,
            OpenIddictConstants.GrantTypes.AuthorizationCode,
            OpenIddictConstants.GrantTypes.ClientCredentials,
            OpenIddictConstants.GrantTypes.DeviceCode,
            OpenIddictConstants.GrantTypes.RefreshToken
        };

        foreach (var grantType in grantTypes)
        {
            if (grantType == OpenIddictConstants.GrantTypes.AuthorizationCode)
            {
                application.Permissions.Add(OpenIddictConstants.Permissions.GrantTypes.AuthorizationCode);
                application.Permissions.Add(OpenIddictConstants.Permissions.ResponseTypes.Code);
            }

            if (grantType == OpenIddictConstants.GrantTypes.AuthorizationCode || grantType == OpenIddictConstants.GrantTypes.Implicit)
            {
                application.Permissions.Add(OpenIddictConstants.Permissions.Endpoints.Authorization);
            }

            if (grantType == OpenIddictConstants.GrantTypes.AuthorizationCode ||
                grantType == OpenIddictConstants.GrantTypes.ClientCredentials ||
                grantType == OpenIddictConstants.GrantTypes.Password ||
                grantType == OpenIddictConstants.GrantTypes.RefreshToken ||
                grantType == OpenIddictConstants.GrantTypes.DeviceCode)
            {
                application.Permissions.Add(OpenIddictConstants.Permissions.Endpoints.Token);
                application.Permissions.Add(OpenIddictConstants.Permissions.Endpoints.Revocation);
                application.Permissions.Add(OpenIddictConstants.Permissions.Endpoints.Introspection);
            }

            if (grantType == OpenIddictConstants.GrantTypes.ClientCredentials)
            {
                application.Permissions.Add(OpenIddictConstants.Permissions.GrantTypes.ClientCredentials);
            }

            if (grantType == OpenIddictConstants.GrantTypes.Implicit)
            {
                application.Permissions.Add(OpenIddictConstants.Permissions.GrantTypes.Implicit);
            }

            if (grantType == OpenIddictConstants.GrantTypes.Password)
            {
                application.Permissions.Add(OpenIddictConstants.Permissions.GrantTypes.Password);
            }

            if (grantType == OpenIddictConstants.GrantTypes.RefreshToken)
            {
                application.Permissions.Add(OpenIddictConstants.Permissions.GrantTypes.RefreshToken);
            }

            if (grantType == OpenIddictConstants.GrantTypes.DeviceCode)
            {
                application.Permissions.Add(OpenIddictConstants.Permissions.GrantTypes.DeviceCode);
                application.Permissions.Add(OpenIddictConstants.Permissions.Endpoints.DeviceAuthorization);
            }

            if (grantType == OpenIddictConstants.GrantTypes.Implicit)
            {
                application.Permissions.Add(OpenIddictConstants.Permissions.ResponseTypes.IdToken);
                if (string.Equals(type, OpenIddictConstants.ClientTypes.Public, StringComparison.OrdinalIgnoreCase))
                {
                    application.Permissions.Add(OpenIddictConstants.Permissions.ResponseTypes.IdTokenToken);
                    application.Permissions.Add(OpenIddictConstants.Permissions.ResponseTypes.Token);
                }
            }

            if (!buildInGrantTypes.Contains(grantType))
            {
                application.Permissions.Add(OpenIddictConstants.Permissions.Prefixes.GrantType + grantType);
            }
        }

        var buildInScopes = new[]
        {
            OpenIddictConstants.Permissions.Scopes.Address,
            OpenIddictConstants.Permissions.Scopes.Email,
            OpenIddictConstants.Permissions.Scopes.Phone,
            OpenIddictConstants.Permissions.Scopes.Profile,
            OpenIddictConstants.Permissions.Scopes.Roles
        };

        foreach (var scope in scopes)
        {
            if (buildInScopes.Contains(scope))
            {
                application.Permissions.Add(scope);
            }
            else
            {
                application.Permissions.Add(OpenIddictConstants.Permissions.Prefixes.Scope + scope);
            }
        }

        if (redirectUris != null)
        {
            foreach (var redirectUri in redirectUris)
            {
                if (!Uri.TryCreate(redirectUri, UriKind.Absolute, out var uri) || !uri.IsWellFormedOriginalString())
                {
                    throw new ApplicationException("Invalid redirect URI: " + redirectUri);
                }

                if (application.RedirectUris.All(x => x != uri))
                {
                    application.RedirectUris.Add(uri);
                }
            }
        }

        if (postLogoutRedirectUris != null)
        {
            foreach (var postLogoutRedirectUri in postLogoutRedirectUris)
            {
                if (!Uri.TryCreate(postLogoutRedirectUri, UriKind.Absolute, out var uri) || !uri.IsWellFormedOriginalString())
                {
                    throw new ApplicationException("Invalid post logout redirect URI:" + postLogoutRedirectUri);
                }

                if (application.PostLogoutRedirectUris.All(x => x != uri))
                {
                    application.PostLogoutRedirectUris.Add(uri);
                }
            }
        }

        if (permissions != null)
        {
            await _permissionDataSeeder.SeedAsync(
                ClientPermissionValueProvider.ProviderName,
                name,
                permissions
            );
        }

        var existingClient = await _applicationRepository.FindByClientIdAsync(name);
        if (existingClient != null)
        {
            await _applicationManager.UpdateAsync(existingClient.ToModel(), application);
        }
        else
        {
            await _applicationManager.CreateAsync(application);
        }
    }
}
