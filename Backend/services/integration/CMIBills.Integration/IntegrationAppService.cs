using CMIBills.Integration.Localization;
using Volo.Abp.Application.Services;

namespace CMIBills.Integration;

public abstract class IntegrationAppService : ApplicationService
{
    protected IntegrationAppService()
    {
        LocalizationResource = typeof(IntegrationResource);
        ObjectMapperContext = typeof(CMIBillsIntegrationModule);
    }
}