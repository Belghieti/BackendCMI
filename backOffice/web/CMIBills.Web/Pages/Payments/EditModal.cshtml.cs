using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.Payment.Shared;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using CMIBills.Payment.Payments;

namespace CMIBills.Payment.Web.Pages.Payments
{
    public abstract class EditModalModelBase : AbpPageModel
    {
        [HiddenInput]
        [BindProperty(SupportsGet = true)]
        public Guid Id { get; set; }

        [BindProperty]
        public PaymentUpdateViewModel Payment { get; set; }

        protected IPaymentsAppService _paymentsAppService;

        public EditModalModelBase(IPaymentsAppService paymentsAppService)
        {
            _paymentsAppService = paymentsAppService;

            Payment = new();
        }

        public virtual async Task OnGetAsync()
        {
            var payment = await _paymentsAppService.GetAsync(Id);
            Payment = ObjectMapper.Map<PaymentDto, PaymentUpdateViewModel>(payment);

        }

        public virtual async Task<NoContentResult> OnPostAsync()
        {

            await _paymentsAppService.UpdateAsync(Id, ObjectMapper.Map<PaymentUpdateViewModel, PaymentUpdateDto>(Payment));
            return NoContent();
        }
    }

    public class PaymentUpdateViewModel : PaymentUpdateDto
    {
    }
}