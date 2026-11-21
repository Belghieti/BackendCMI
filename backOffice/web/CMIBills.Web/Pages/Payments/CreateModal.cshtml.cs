using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.Payment.Shared;
using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using CMIBills.Payment.Payments;

namespace CMIBills.Payment.Web.Pages.Payments
{
    public abstract class CreateModalModelBase : AbpPageModel
    {

        [BindProperty]
        public PaymentCreateViewModel Payment { get; set; }

        protected IPaymentsAppService _paymentsAppService;

        public CreateModalModelBase(IPaymentsAppService paymentsAppService)
        {
            _paymentsAppService = paymentsAppService;

            Payment = new();
        }

        public virtual async Task OnGetAsync()
        {
            Payment = new PaymentCreateViewModel();

            await Task.CompletedTask;
        }

        public virtual async Task<IActionResult> OnPostAsync()
        {

            await _paymentsAppService.CreateAsync(ObjectMapper.Map<PaymentCreateViewModel, PaymentCreateDto>(Payment));
            return NoContent();
        }
    }

    public class PaymentCreateViewModel : PaymentCreateDto
    {
    }
}