using CMIBills.Payment.Localization;
using Volo.Abp.Application.Services;

namespace CMIBills.Payment;

public abstract class PaymentAppService : ApplicationService
{
    protected PaymentAppService()
    {
        LocalizationResource = typeof(PaymentResource);
        ObjectMapperContext = typeof(CMIBillsPaymentModule);
    }
}