using CMIBills.Reconciliation.Localization;
using Volo.Abp.Application.Services;

namespace CMIBills.Reconciliation;

public abstract class ReconciliationAppService : ApplicationService
{
    protected ReconciliationAppService()
    {
        LocalizationResource = typeof(ReconciliationResource);
        ObjectMapperContext = typeof(CMIBillsReconciliationModule);
    }
}