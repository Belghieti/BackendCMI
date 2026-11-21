using Volo.Abp.Ui.Branding;
using Volo.Abp.DependencyInjection;
using Microsoft.Extensions.Localization;
using CMIBills.Web.Public.Localization;

namespace CMIBills.Web.Public;

[Dependency(ReplaceServices = true)]
public class CMIBillsBrandingProvider : DefaultBrandingProvider
{
    private IStringLocalizer<CMIBillsWebPublicResource> _localizer;

    public CMIBillsBrandingProvider(IStringLocalizer<CMIBillsWebPublicResource> localizer)
    {
        _localizer = localizer;
    }

    public override string AppName => _localizer["CMIBills"];
}
