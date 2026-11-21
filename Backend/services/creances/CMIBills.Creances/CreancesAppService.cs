using CMIBills.Creances.Localization;
using Volo.Abp.Application.Services;

namespace CMIBills.Creances;

public abstract class CreancesAppService : ApplicationService
{
    protected CreancesAppService()
    {
        LocalizationResource = typeof(CreancesResource);
        ObjectMapperContext = typeof(CMIBillsCreancesModule);
    }
}