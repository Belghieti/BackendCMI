using POSAuthClient.Localization;
using Volo.Abp.Application.Services;

namespace POSAuthClient;

public abstract class POSAuthClientAppService : ApplicationService
{
    protected POSAuthClientAppService()
    {
        LocalizationResource = typeof(POSAuthClientResource);
        ObjectMapperContext = typeof(POSAuthClientModule);
    }
}
