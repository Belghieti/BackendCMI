using CMIBills.MerchantConfiguration.TerminalTypes;
using CMIBills.Payment.PaymentMethods;
using CMIBills.Payment.Web.Pages.PaymentMethods;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using static CMIBills.MerchantConfiguration.Permissions.MerchantConfigurationPermissions;
using static CMIBills.Payment.Permissions.PaymentPermissions;

namespace CMIBills.Web.Pages.PaymentMethods
{
    public class DetailModalModelBase : AbpPageModel
    {
        [HiddenInput]
        [BindProperty(SupportsGet = true)]
        public Guid Id { get; set; }
        protected IPaymentMethodsAppService _paymentMethodsAppService;
        public PaymentMethodDto PaymentMethod { get; set; }

        public DetailModalModelBase(IPaymentMethodsAppService paymentMethodsAppService)
        {
            _paymentMethodsAppService = paymentMethodsAppService;
        }
        public async Task OnGetAsync(Guid id)
        {
           var req = await _paymentMethodsAppService.GetAsync(id);
            PaymentMethod = req;
        }
    }
}
