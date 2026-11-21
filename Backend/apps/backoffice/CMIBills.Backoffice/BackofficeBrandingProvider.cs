using Microsoft.Extensions.Localization;
using CMIBills.Backoffice.Localization;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Ui.Branding;

namespace CMIBills.Backoffice;

[Dependency(ReplaceServices = true)]
public class BackofficeBrandingProvider : DefaultBrandingProvider
{
    private IStringLocalizer<BackofficeResource> _localizer;

    public BackofficeBrandingProvider(IStringLocalizer<BackofficeResource> localizer)
    {
        _localizer = localizer;
    }

    public override string AppName => _localizer["Backoffice"];
}
