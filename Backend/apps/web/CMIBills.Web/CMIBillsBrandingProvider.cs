using Microsoft.Extensions.Localization;
using CMIBills.LanguageService.Localization;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Ui.Branding;

namespace CMIBills.Web;

[Dependency(ReplaceServices = true)]
public class CMIBillsBrandingProvider : DefaultBrandingProvider
{
    private IStringLocalizer<LanguageServiceResource> _localizer;

    public CMIBillsBrandingProvider(IStringLocalizer<LanguageServiceResource> localizer)
    {
        _localizer = localizer;
    }

    public override string AppName => _localizer["CMIBills"];
}
