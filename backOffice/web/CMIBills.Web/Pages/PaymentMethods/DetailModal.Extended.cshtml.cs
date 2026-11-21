using CMIBills.Payment.PaymentMethods;

namespace CMIBills.Web.Pages.PaymentMethods
{
    public class DetailModalModel : DetailModalModelBase
    {  
        public DetailModalModel(IPaymentMethodsAppService paymentMethodsAppService)
            : base(paymentMethodsAppService)
        {
        }
    }
}
