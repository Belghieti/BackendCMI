using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.Payment.Shared;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using CMIBills.Payment.PaymentModes;

namespace CMIBills.Payment.Web.Pages.PaymentModes
{
    public abstract class EditModalModelBase : AbpPageModel
    {
        [HiddenInput]
        [BindProperty(SupportsGet = true)]
        public int Id { get; set; }

        [BindProperty]
        public PaymentModeUpdateViewModel PaymentMode { get; set; }

        protected IPaymentModesAppService _paymentModesAppService;

        public EditModalModelBase(IPaymentModesAppService paymentModesAppService)
        {
            _paymentModesAppService = paymentModesAppService;

            PaymentMode = new();
        }

        public virtual async Task OnGetAsync()
        {
            var paymentMode = await _paymentModesAppService.GetAsync(Id);
            PaymentMode = ObjectMapper.Map<PaymentModeDto, PaymentModeUpdateViewModel>(paymentMode);

        }

        public virtual async Task<NoContentResult> OnPostAsync()
        {

            await _paymentModesAppService.UpdateAsync(Id, ObjectMapper.Map<PaymentModeUpdateViewModel, PaymentModeUpdateDto>(PaymentMode));
            return NoContent();
        }
    }

    public class PaymentModeUpdateViewModel : PaymentModeUpdateDto
    {
    }
}