using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.Payment.Shared;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using CMIBills.Payment.Refunds;

namespace CMIBills.Payment.Web.Pages.Refunds
{
    public abstract class EditModalModelBase : AbpPageModel
    {
        [HiddenInput]
        [BindProperty(SupportsGet = true)]
        public Guid Id { get; set; }

        [BindProperty]
        public RefundUpdateViewModel Refund { get; set; }

        protected IRefundsAppService _refundsAppService;

        public EditModalModelBase(IRefundsAppService refundsAppService)
        {
            _refundsAppService = refundsAppService;

            Refund = new();
        }

        public virtual async Task OnGetAsync()
        {
            var refund = await _refundsAppService.GetAsync(Id);
            Refund = ObjectMapper.Map<RefundDto, RefundUpdateViewModel>(refund);

        }

        public virtual async Task<NoContentResult> OnPostAsync()
        {

            await _refundsAppService.UpdateAsync(Id, ObjectMapper.Map<RefundUpdateViewModel, RefundUpdateDto>(Refund));
            return NoContent();
        }
    }

    public class RefundUpdateViewModel : RefundUpdateDto
    {
    }
}