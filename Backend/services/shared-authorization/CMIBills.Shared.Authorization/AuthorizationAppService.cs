using CMIBills.Shared.Authorization.Localization;
using Volo.Abp.Application.Services;

namespace CMIBills.Shared.Authorization;

public abstract class AuthorizationAppService : ApplicationService
{
    protected AuthorizationAppService()
    {
        LocalizationResource = typeof(AuthorizationResource);
        ObjectMapperContext = typeof(AuthorizationModule);
    }
}
