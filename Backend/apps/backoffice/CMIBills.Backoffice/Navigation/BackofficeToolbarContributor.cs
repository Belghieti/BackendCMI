using Volo.Abp.AspNetCore.Mvc.UI.Theme.Shared.Toolbars;

namespace CMIBills.Backoffice.Navigation;

public class BackofficeToolbarContributor : IToolbarContributor
{
    public virtual Task ConfigureToolbarAsync(IToolbarConfigurationContext context)
    {
        if (context.Toolbar.Name != StandardToolbars.Main)
        {
            return Task.CompletedTask;
        }

        return Task.CompletedTask;
    }
}
