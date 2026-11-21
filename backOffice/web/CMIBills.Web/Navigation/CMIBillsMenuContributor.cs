using CMIBills.Payment.Permissions;
using CMIBills.Payment.Localization;
using CMIBills.Creances.Permissions;
using CMIBills.Creances.Localization;
using CMIBills.POSAuthentication.Permissions;
using CMIBills.POSAuthentication.Localization;
using CMIBills.MerchantConfiguration.Permissions;
using CMIBills.MerchantConfiguration.Localization;
using CMIBills.ThemeManagement.Localization;
using CMIBills.ThemeManagement.Permissions;
using System.Collections.Generic;
using Microsoft.AspNetCore.Authorization;
using Localization.Resources.AbpUi;
using Microsoft.Extensions.Options;
using CMIBills.AdministrationService.Permissions;
using Volo.Abp.Account.AuthorityDelegation;
using Volo.Abp.Account.Localization;
using Volo.Abp.UI.Navigation;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Identity.Web.Navigation;
using Volo.Abp.SettingManagement.Web.Navigation;
using Volo.Abp.Users;
using Volo.Abp.OpenIddict.Pro.Web.Menus;
using Volo.Abp.AuditLogging.Web.Navigation;
using Volo.FileManagement.Web.Navigation;
using Volo.Abp.LanguageManagement.Navigation;
using CMIBills.LanguageService.Localization;
using Volo.Abp.TextTemplateManagement.Web.Navigation;
using Volo.Saas.Host.Navigation;

namespace CMIBills.Web.Navigation;

public class CMIBillsMenuContributor : IMenuContributor
{
    private readonly IConfiguration _configuration;

    public CMIBillsMenuContributor(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public async Task ConfigureMenuAsync(MenuConfigurationContext context)
    {
        if (context.Menu.Name == StandardMenus.Main)
        {
            await ConfigureMainMenuAsync(context);
        }
        else if (context.Menu.Name == StandardMenus.User)
        {
            await ConfigureUserMenuAsync(context);
        }
    }

    private static async Task ConfigureMainMenuAsync(MenuConfigurationContext context)
    {
        var l = context.GetLocalizer<LanguageServiceResource>();

        //Home
        context.Menu.AddItem(
            new ApplicationMenuItem(
                CMIBillsMenus.Home,
                l["Menu:Home"],
                "~/",
                icon: "fa fa-home",
                order: 0
            )
        );

        //HostDashboard
        context.Menu.AddItem(
            new ApplicationMenuItem(
                CMIBillsMenus.HostDashboard,
                l["Menu:Dashboard"],
                "~/HostDashboard",
                icon: "fa fa-line-chart",
                order: 2
            ).RequirePermissions(AdministrationServicePermissions.Dashboard.Host)
        );

        //TenantDashboard
        context.Menu.AddItem(
            new ApplicationMenuItem(
                CMIBillsMenus.TenantDashboard,
                l["Menu:Dashboard"],
                "~/Dashboard",
                icon: "fa fa-line-chart",
                order: 2
            ).RequirePermissions(AdministrationServicePermissions.Dashboard.Tenant)
        );

        //Administration
        var administration = context.Menu.GetAdministration();
        administration.Order = 5;

        //Administration->Saas
        context.Menu.SetSubItemOrder(SaasHostMenuNames.GroupName, 3);

        //File management
        context.Menu.SetSubItemOrder(FileManagementMenuNames.GroupName, 4);

        //Administration->Identity
        administration.SetSubItemOrder(IdentityMenuNames.GroupName, 2);

        //Administration->OpenIddict
        administration.SetSubItemOrder(OpenIddictProMenus.GroupName, 3);

        //Administration->Language Management
        administration.SetSubItemOrder(LanguageManagementMenuNames.GroupName, 4);

        //Administration->Text Template Management
        administration.SetSubItemOrder(TextTemplateManagementMainMenuNames.GroupName, 5);

        //Administration->Audit Logs
        administration.SetSubItemOrder(AbpAuditLoggingMainMenuNames.GroupName, 6);

        //Administration->Settings
        administration.SetSubItemOrder(SettingManagementMenuNames.GroupName, 7);

        //var actorManagementMenu = new ApplicationMenuItem(
        //    "ActorManagement",
        //    context.GetLocalizer<MerchantConfigurationResource>()["Menu:ActorManagement"],
        //    icon: "fa fa-users",
        //    order: 6 // ordre parmi les autres menus
        //);

        //// Ajout des sous-menus
        //actorManagementMenu.AddItem(new ApplicationMenuItem(
        //    CMIBillsMenus.Actors,
        //    context.GetLocalizer<MerchantConfigurationResource>()["Menu:Actors"],
        //    url: "/Actors",
        //    icon: "fa fa-user",
        //    requiredPermissionName: MerchantConfigurationPermissions.Actors.Default
        //));

        //actorManagementMenu.AddItem(new ApplicationMenuItem(
        //    CMIBillsMenus.ActorTypes,
        //    context.GetLocalizer<MerchantConfigurationResource>()["Menu:ActorTypes"],
        //    url: "/ActorTypes",
        //    icon: "fa fa-id-badge",
        //    requiredPermissionName: MerchantConfigurationPermissions.ActorTypes.Default
        //));
        //// Sous-menu Actor Relations
        //actorManagementMenu.AddItem(new ApplicationMenuItem(
        //    CMIBillsMenus.ActorRelations,
        //    context.GetLocalizer<MerchantConfigurationResource>()["Menu:ActorRelations"],
        //    url: "/ActorRelations",
        //    icon: "fa fa-link",
        //    requiredPermissionName: MerchantConfigurationPermissions.ActorRelations.Default
        //));

        //// Sous-menu Actor Relation Types
        //actorManagementMenu.AddItem(new ApplicationMenuItem(
        //    CMIBillsMenus.ActorRelationTypes,
        //    context.GetLocalizer<MerchantConfigurationResource>()["Menu:ActorRelationTypes"],
        //    url: "/ActorRelationTypes",
        //    icon: "fa fa-sitemap",
        //    requiredPermissionName: MerchantConfigurationPermissions.ActorRelationTypes.Default
        //));
        // Ajouter le menu parent � la racine du menu principal
        //context.Menu.AddItem(actorManagementMenu);

        // Cr�ation du menu parent "Gestion des Operators"
        var operatorManagementMenu = new ApplicationMenuItem(
            "OperatorManagement",
            context.GetLocalizer<MerchantConfigurationResource>()["Menu:OperatorManagement"],
            icon: "fa fa-user-tie",
            order: 7 // ordre parmi les autres menus
        );

        // Ajout des sous-menus
        operatorManagementMenu.AddItem(new ApplicationMenuItem(
            CMIBillsMenus.Operators,
            context.GetLocalizer<MerchantConfigurationResource>()["Menu:Operators"],
            url: "/Operators",
            icon: "fa fa-user",
            requiredPermissionName: MerchantConfigurationPermissions.Operators.Default
        ));

        operatorManagementMenu.AddItem(new ApplicationMenuItem(
            CMIBillsMenus.OperatorTypes,
            context.GetLocalizer<MerchantConfigurationResource>()["Menu:OperatorTypes"],
            url: "/OperatorTypes",
            icon: "fa fa-id-badge",
            requiredPermissionName: MerchantConfigurationPermissions.OperatorTypes.Default
        ));

        operatorManagementMenu.AddItem(new ApplicationMenuItem(
            CMIBillsMenus.OperatorBillers,
            context.GetLocalizer<MerchantConfigurationResource>()["Menu:OperatorBillers"],
            url: "/OperatorBillers",
            icon: "fa fa-handshake",
            requiredPermissionName: MerchantConfigurationPermissions.OperatorBillers.Default
        ));

        // Ajouter le menu parent � la racine du menu principal
        context.Menu.AddItem(operatorManagementMenu);

        // Cr�ation du menu parent "Gestion du PDV"
        var pdvManagementMenu = new ApplicationMenuItem(
            "PdvManagement",
            context.GetLocalizer<MerchantConfigurationResource>()["Menu:PdvManagement"],
            icon: "fa fa-store",
            order: 8
        );

        // Ajout des sous-menus
        pdvManagementMenu.AddItem(new ApplicationMenuItem(
            CMIBillsMenus.PdvTypes,
            context.GetLocalizer<MerchantConfigurationResource>()["Menu:PdvTypes"],
            url: "/PdvTypes",
            icon: "fa fa-list",
            requiredPermissionName: MerchantConfigurationPermissions.PdvTypes.Default
        ));

        pdvManagementMenu.AddItem(new ApplicationMenuItem(
            CMIBillsMenus.PointsOfServices,
            context.GetLocalizer<MerchantConfigurationResource>()["Menu:PointsOfServices"],
            url: "/PointsOfServices",
            icon: "fa fa-map-marker-alt",
            requiredPermissionName: MerchantConfigurationPermissions.PointsOfServices.Default
        ));

        // Ajouter le menu parent � la racine du menu principal
        context.Menu.AddItem(pdvManagementMenu);

        // Cr�ation du menu parent "Gestion des Terminals"
        var terminalsManagementMenu = new ApplicationMenuItem(
            "TerminalsManagement",
            context.GetLocalizer<MerchantConfigurationResource>()["Menu:TerminalsManagement"],
            icon: "fa fa-terminal",
            order: 9
        );
        terminalsManagementMenu.AddItem(
            new ApplicationMenuItem(
                CMIBillsMenus.Terminals,
                context.GetLocalizer<POSAuthenticationResource>()["Menu:Terminals"],
                url: "/Terminals",
                icon: "fa fa-file-alt",
                requiredPermissionName: POSAuthenticationPermissions.Terminals.Default)
        );

        // Ajout des sous-menus
        terminalsManagementMenu.AddItem(new ApplicationMenuItem(
            CMIBillsMenus.TerminalBrands,
            context.GetLocalizer<MerchantConfigurationResource>()["Menu:TerminalBrands"],
            url: "/TerminalBrands",
            icon: "fa fa-cog",
            requiredPermissionName: MerchantConfigurationPermissions.TerminalBrands.Default
        ));

        terminalsManagementMenu.AddItem(new ApplicationMenuItem(
            CMIBillsMenus.TerminalModels,
            context.GetLocalizer<MerchantConfigurationResource>()["Menu:TerminalModels"],
            url: "/TerminalModels",
            icon: "fa fa-box",
            requiredPermissionName: MerchantConfigurationPermissions.TerminalModels.Default
        ));

        terminalsManagementMenu.AddItem(new ApplicationMenuItem(
            CMIBillsMenus.TerminalTypes,
            context.GetLocalizer<MerchantConfigurationResource>()["Menu:TerminalTypes"],
            url: "/TerminalTypes",
            icon: "fa fa-list",
            requiredPermissionName: MerchantConfigurationPermissions.TerminalTypes.Default
        ));

        terminalsManagementMenu.AddItem(new ApplicationMenuItem(
            CMIBillsMenus.TerminalCapacities,
            context.GetLocalizer<MerchantConfigurationResource>()["Menu:TerminalCapacities"],
            url: "/TerminalCapacities",
            icon: "fa fa-arrows-alt",
            requiredPermissionName: MerchantConfigurationPermissions.TerminalCapacities.Default
        ));

        terminalsManagementMenu.AddItem(new ApplicationMenuItem(
            CMIBillsMenus.TerminalStatuses,
            context.GetLocalizer<MerchantConfigurationResource>()["Menu:TerminalStatuses"],
            url: "/TerminalStatuses",
            icon: "fa fa-info-circle",
            requiredPermissionName: MerchantConfigurationPermissions.TerminalStatuses.Default
        ));

        terminalsManagementMenu.AddItem(new ApplicationMenuItem(
            CMIBillsMenus.TerminalOperatingSystems,
            context.GetLocalizer<MerchantConfigurationResource>()["Menu:TerminalOperatingSystems"],
            url: "/TerminalOperatingSystems",
            icon: "fa fa-desktop",
            requiredPermissionName: MerchantConfigurationPermissions.TerminalOperatingSystems.Default
        ));

        // Ajouter le menu parent � la racine du menu principal
        context.Menu.AddItem(terminalsManagementMenu);

        var billersMenu = new ApplicationMenuItem(
            "BillersManagement",
            context.GetLocalizer<MerchantConfigurationResource>()["Menu:BillersManagement"],
            icon: "fa fa-building",
            order: 10
        );

        // Sous-menu Billers
        billersMenu.AddItem(new ApplicationMenuItem(
            CMIBillsMenus.Billers,
            context.GetLocalizer<MerchantConfigurationResource>()["Menu:Billers"],
            url: "/Billers",
            icon: "fa fa-file-alt",
            requiredPermissionName: MerchantConfigurationPermissions.Billers.Default
        ));

        // Ajout du menu parent au menu principal
        context.Menu.AddItem(billersMenu);

        var creancesMenu = new ApplicationMenuItem(
            "CreancesManagement",
            context.GetLocalizer<CreancesResource>()["Menu:CreancesManagement"],
            icon: "fa fa-file-invoice",
            order: 11
        );

        // Sous-menu Bills
        creancesMenu.AddItem(new ApplicationMenuItem(
            CMIBillsMenus.Bills,
            context.GetLocalizer<CreancesResource>()["Menu:Bills"],
            url: "/Bills",
            icon: "fa fa-file-alt",
            requiredPermissionName: CreancesPermissions.Bills.Default
        ));

        // Ajout du menu parent au menu principal
        context.Menu.AddItem(creancesMenu);

        // Création du menu parent "Gestion des Thèmes"
        var themeManagementMenu = new ApplicationMenuItem(
            "ThemeManagement",
            context.GetLocalizer<ThemeManagementResource>()["Menu:ThemeManagement"],
            icon: "fa fa-palette",
            order: 12
        );

        // Sous-menu CreditorThemes
        themeManagementMenu.AddItem(new ApplicationMenuItem(
            CMIBillsMenus.CreditorThemes,
            context.GetLocalizer<ThemeManagementResource>()["Menu:CreditorThemes"],
            url: "/CreditorThemes",
            icon: "fa fa-paint-brush",
            requiredPermissionName: ThemeManagementPermissions.CreditorThemes.Default
        ));

        // Ajout du menu parent au menu principal
        context.Menu.AddItem(themeManagementMenu);

        //context.Menu.AddItem(
        //    new ApplicationMenuItem(
        //        CMIBillsMenus.ActorPaymentMethods,
        //        context.GetLocalizer<MerchantConfigurationResource>()["Menu:ActorPaymentMethods"],
        //        url: "/ActorPaymentMethods",
        //        icon: "fa fa-file-alt",
        //        requiredPermissionName: MerchantConfigurationPermissions.ActorPaymentMethods.Default)
        //);

        //context.Menu.AddItem(
        //    new ApplicationMenuItem(
        //        CMIBillsMenus.AuthChallenges,
        //        context.GetLocalizer<POSAuthenticationResource>()["Menu:AuthChallenges"],
        //        url: "/AuthChallenges",
        //        icon: "fa fa-file-alt",
        //        requiredPermissionName: POSAuthenticationPermissions.AuthChallenges.Default)
        //);

        context.Menu.AddItem(
            new ApplicationMenuItem(
                CMIBillsMenus.PaymentMethods,
                context.GetLocalizer<PaymentResource>()["Menu:PaymentMethods"],
                url: "/PaymentMethods",
                icon: "fa fa-file-alt",
                requiredPermissionName: PaymentPermissions.PaymentMethods.Default)
        );

        context.Menu.AddItem(
            new ApplicationMenuItem(
                CMIBillsMenus.Receipts,
                context.GetLocalizer<PaymentResource>()["Menu:Receipts"],
                url: "/Receipts",
                icon: "fa fa-file-alt",
                requiredPermissionName: PaymentPermissions.Receipts.Default)
        );

        //context.Menu.AddItem(
        //    new ApplicationMenuItem(
        //        CMIBillsMenus.ActorRelationTypes,
        //        context.GetLocalizer<MerchantConfigurationResource>()["Menu:ActorRelationTypes"],
        //        url: "/ActorRelationTypes",
        //        icon: "fa fa-file-alt",
        //        requiredPermissionName: MerchantConfigurationPermissions.ActorRelationTypes.Default)
        //);

        //context.Menu.AddItem(
        //    new ApplicationMenuItem(
        //        CMIBillsMenus.ActorRelations,
        //        context.GetLocalizer<MerchantConfigurationResource>()["Menu:ActorRelations"],
        //        url: "/ActorRelations",
        //        icon: "fa fa-file-alt",
        //        requiredPermissionName: MerchantConfigurationPermissions.ActorRelations.Default)
        //);

        context.Menu.AddItem(
            new ApplicationMenuItem(
                CMIBillsMenus.Payments,
                context.GetLocalizer<PaymentResource>()["Menu:Payments"],
                url: "/Payments",
                icon: "fa fa-file-alt",
                requiredPermissionName: PaymentPermissions.Payments.Default)
        );

<<<<<<< HEAD
//context.Menu.AddItem(
//    new ApplicationMenuItem(
//        CMIBillsMenus.BillGroups,
//        context.GetLocalizer<MerchantConfigurationResource>()["Menu:BillGroups"],
//        url: "/BillGroups",
//        icon: "fa fa-file-alt",
//        requiredPermissionName: MerchantConfigurationPermissions.BillGroups.Default)
//);
//context.Menu.AddItem(
//    new ApplicationMenuItem(
//        CMIBillsMenus.Payments,
//        context.GetLocalizer<PaymentResource>()["Menu:Payments"],
//        url: "/Payments",
//        icon: "fa fa-file-alt",
//        requiredPermissionName: PaymentPermissions.Payments.Default)
//);
=======
        context.Menu.AddItem(
            new ApplicationMenuItem(
                CMIBillsMenus.BillGroups,
                context.GetLocalizer<MerchantConfigurationResource>()["Menu:BillGroups"],
                url: "/BillGroups",
                icon: "fa fa-file-alt",
                requiredPermissionName: MerchantConfigurationPermissions.BillGroups.Default)
        );

        context.Menu.AddItem(
            new ApplicationMenuItem(
                CMIBillsMenus.Forms,
                context.GetLocalizer<MerchantConfigurationResource>()["Menu:Forms"],
                url: "/Forms",
                icon: "fa fa-file-alt",
                requiredPermissionName: MerchantConfigurationPermissions.Forms.Default)
        );

        context.Menu.AddItem(
            new ApplicationMenuItem(
                CMIBillsMenus.MenuLines,
                context.GetLocalizer<MerchantConfigurationResource>()["Menu:MenuLines"],
                url: "/MenuLines",
                icon: "fa fa-file-alt",
                requiredPermissionName: MerchantConfigurationPermissions.MenuLines.Default)
        );

			context.Menu.AddItem(
                new ApplicationMenuItem(
                    CMIBillsMenus.Refunds,
                    context.GetLocalizer<PaymentResource>()["Menu:Refunds"],
                    url: "/Refunds",
                    icon: "fa fa-file-alt",
                    requiredPermissionName: PaymentPermissions.Refunds.Default)
			);

			context.Menu.AddItem(
                new ApplicationMenuItem(
                    CMIBillsMenus.UserActorAssignments,
                    context.GetLocalizer<MerchantConfigurationResource>()["Menu:UserActorAssignments"],
                    url: "/UserActorAssignments",
                    icon: "fa fa-file-alt",
                    requiredPermissionName: MerchantConfigurationPermissions.UserActorAssignments.Default)
			);

			context.Menu.AddItem(
                new ApplicationMenuItem(
                    CMIBillsMenus.ActorPaymentMethods,
                    context.GetLocalizer<MerchantConfigurationResource>()["Menu:ActorPaymentMethods"],
                    url: "/ActorPaymentMethods",
                    icon: "fa fa-file-alt",
                    requiredPermissionName: MerchantConfigurationPermissions.ActorPaymentMethods.Default)
			);

			context.Menu.AddItem(
                new ApplicationMenuItem(
                    CMIBillsMenus.PaymentModes,
                    context.GetLocalizer<PaymentResource>()["Menu:PaymentModes"],
                    url: "/PaymentModes",
                    icon: "fa fa-file-alt",
                    requiredPermissionName: PaymentPermissions.PaymentModes.Default)
			);

			context.Menu.AddItem(
                new ApplicationMenuItem(
                    CMIBillsMenus.ActorPaymentModes,
                    context.GetLocalizer<PaymentResource>()["Menu:ActorPaymentModes"],
                    url: "/ActorPaymentModes",
                    icon: "fa fa-file-alt",
                    requiredPermissionName: PaymentPermissions.ActorPaymentModes.Default)
			);
}

    private Task ConfigureUserMenuAsync(MenuConfigurationContext context)
    {
        var currentUser = context.ServiceProvider.GetRequiredService<ICurrentUser>();
        var options = context.ServiceProvider.GetRequiredService<IOptions<AbpAccountAuthorityDelegationOptions>>();

        var uiResource = context.GetLocalizer<AbpUiResource>();
        var accountResource = context.GetLocalizer<AccountResource>();

        var authServerUrl = _configuration["AuthServer:Authority"] ?? "~";
        var returnUrl = _configuration["App:SelfUrl"] ?? "";

        context.Menu.AddItem(new ApplicationMenuItem("Account.LinkedAccounts", accountResource["LinkedAccounts"], url: "javascript:void(0)", icon: "fa fa-link"));
        if (currentUser.FindImpersonatorUserId() == null && options.Value.EnableDelegatedImpersonation)
        {
            context.Menu.AddItem(new ApplicationMenuItem("Account.AuthorityDelegation", accountResource["AuthorityDelegation"], url: "javascript:void(0)", icon: "fa fa-users"));
        }
        context.Menu.AddItem(new ApplicationMenuItem("Account.Manage", accountResource["MyAccount"], $"{authServerUrl.EnsureEndsWith('/')}Account/Manage", icon: "fa fa-cog", order: 1000, target: "_blank").RequireAuthenticated());
        context.Menu.AddItem(new ApplicationMenuItem("Account.SecurityLogs", accountResource["MySecurityLogs"], $"{authServerUrl.EnsureEndsWith('/')}Account/SecurityLogs", icon: "fa fa-user-shield", target: "_blank").RequireAuthenticated());
        context.Menu.AddItem(new ApplicationMenuItem("Account.Sessions", accountResource["Sessions"], url: $"{authServerUrl.EnsureEndsWith('/')}Account/Sessions", icon: "fa fa-clock", target: "_blank").RequireAuthenticated());
        context.Menu.AddItem(new ApplicationMenuItem("Account.Logout", uiResource["Logout"], url: "~/Account/Logout", icon: "fa fa-power-off", order: int.MaxValue - 1000).RequireAuthenticated());

        return Task.CompletedTask;
    }
}