using CMIBills.Shared.Localization;
using Volo.Abp.Application.Services;

namespace CMIBills.Shared;

public abstract class SharedAppService : ApplicationService
{
    protected SharedAppService()
    {
        LocalizationResource = typeof(SharedResource);
        ObjectMapperContext = typeof(SharedModule);
    }
}
