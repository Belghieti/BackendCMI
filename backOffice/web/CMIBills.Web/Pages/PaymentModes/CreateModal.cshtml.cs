using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.Payment.Shared;
using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using CMIBills.Payment.PaymentModes;

namespace CMIBills.Payment.Web.Pages.PaymentModes
{
    public abstract class CreateModalModelBase : AbpPageModel
    {

        [BindProperty]
        public PaymentModeCreateViewModel PaymentMode { get; set; }

        protected IPaymentModesAppService _paymentModesAppService;

        public CreateModalModelBase(IPaymentModesAppService paymentModesAppService)
        {
            _paymentModesAppService = paymentModesAppService;

            PaymentMode = new();
        }

        public virtual async Task OnGetAsync()
        {
            PaymentMode = new PaymentModeCreateViewModel();

            await Task.CompletedTask;
        }

        public virtual async Task<IActionResult> OnPostAsync()
        {

            await _paymentModesAppService.CreateAsync(ObjectMapper.Map<PaymentModeCreateViewModel, PaymentModeCreateDto>(PaymentMode));
            return NoContent();
        }
    }

    public class PaymentModeCreateViewModel : PaymentModeCreateDto
    {
    }
}