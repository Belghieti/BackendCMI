using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.Payment.Shared;
using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using CMIBills.Payment.PaymentMethods;

namespace CMIBills.Payment.Web.Pages.PaymentMethods
{
    public abstract class CreateModalModelBase : AbpPageModel
    {

        [BindProperty]
        public PaymentMethodCreateViewModel PaymentMethod { get; set; }

        protected IPaymentMethodsAppService _paymentMethodsAppService;

        public CreateModalModelBase(IPaymentMethodsAppService paymentMethodsAppService)
        {
            _paymentMethodsAppService = paymentMethodsAppService;

            PaymentMethod = new();
        }

        public virtual async Task OnGetAsync()
        {
            PaymentMethod = new PaymentMethodCreateViewModel();

            await Task.CompletedTask;
        }

        public virtual async Task<IActionResult> OnPostAsync()
        {

            await _paymentMethodsAppService.CreateAsync(ObjectMapper.Map<PaymentMethodCreateViewModel, PaymentMethodCreateDto>(PaymentMethod));
            return NoContent();
        }
    }

    public class PaymentMethodCreateViewModel : PaymentMethodCreateDto
    {
    }
}