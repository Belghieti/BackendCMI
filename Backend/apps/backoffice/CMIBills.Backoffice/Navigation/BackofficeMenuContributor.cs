using Localization.Resources.AbpUi;
using Microsoft.Extensions.Options;
using CMIBills.Backoffice.Localization;
using Volo.Abp.UI.Navigation;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Users;

namespace CMIBills.Backoffice.Navigation;

public class BackofficeMenuContributor : IMenuContributor
{
    private readonly IConfiguration _configuration;

    public BackofficeMenuContributor(IConfiguration configuration)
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
        var l = context.GetLocalizer<BackofficeResource>();
    }

    private Task ConfigureUserMenuAsync(MenuConfigurationContext context)
    {
        return Task.CompletedTask;
    }
}
