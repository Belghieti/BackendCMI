using CMIBills.ThemeManagement.Localization;
using Volo.Abp.Application.Services;

namespace CMIBills.ThemeManagement;

public abstract class ThemeManagementAppService : ApplicationService
{
    protected ThemeManagementAppService()
    {
        LocalizationResource = typeof(ThemeManagementResource);
        ObjectMapperContext = typeof(CMIBillsThemeManagementModule);
    }
}
