using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.Payment.Shared;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using CMIBills.Payment.PaymentMethods;

namespace CMIBills.Payment.Web.Pages.PaymentMethods
{
    public abstract class EditModalModelBase : AbpPageModel
    {
        [HiddenInput]
        [BindProperty(SupportsGet = true)]
        public Guid Id { get; set; }

        [BindProperty]
        public PaymentMethodUpdateViewModel PaymentMethod { get; set; }

        protected IPaymentMethodsAppService _paymentMethodsAppService;

        public EditModalModelBase(IPaymentMethodsAppService paymentMethodsAppService)
        {
            _paymentMethodsAppService = paymentMethodsAppService;

            PaymentMethod = new();
        }

        public virtual async Task OnGetAsync()
        {
            var paymentMethod = await _paymentMethodsAppService.GetAsync(Id);
            PaymentMethod = ObjectMapper.Map<PaymentMethodDto, PaymentMethodUpdateViewModel>(paymentMethod);

        }

        public virtual async Task<NoContentResult> OnPostAsync()
        {

            await _paymentMethodsAppService.UpdateAsync(Id, ObjectMapper.Map<PaymentMethodUpdateViewModel, PaymentMethodUpdateDto>(PaymentMethod));
            return NoContent();
        }
    }

    public class PaymentMethodUpdateViewModel : PaymentMethodUpdateDto
    {
    }
}