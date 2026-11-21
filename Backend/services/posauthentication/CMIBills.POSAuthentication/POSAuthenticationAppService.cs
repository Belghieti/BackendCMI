using CMIBills.POSAuthentication.Localization;
using Volo.Abp.Application.Services;

namespace CMIBills.POSAuthentication;

public abstract class POSAuthenticationAppService : ApplicationService
{
    protected POSAuthenticationAppService()
    {
        LocalizationResource = typeof(POSAuthenticationResource);
        ObjectMapperContext = typeof(CMIBillsPOSAuthenticationModule);
    }
}