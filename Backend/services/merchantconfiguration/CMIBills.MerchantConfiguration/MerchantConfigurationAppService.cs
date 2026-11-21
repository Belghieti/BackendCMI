using CMIBills.MerchantConfiguration.Localization;
using Volo.Abp.Application.Services;

namespace CMIBills.MerchantConfiguration;

public abstract class MerchantConfigurationAppService : ApplicationService
{
    protected MerchantConfigurationAppService()
    {
        LocalizationResource = typeof(MerchantConfigurationResource);
        ObjectMapperContext = typeof(CMIBillsMerchantConfigurationModule);
    }
}