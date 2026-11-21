using Volo.Abp.DependencyInjection;
using Volo.Abp.Ui.Branding;

namespace CMIBills.AuthServer;

[Dependency(ReplaceServices = true)]
public class BrandingProvider : DefaultBrandingProvider
{
    public override string AppName => "CMIBills Authentication Server";
}