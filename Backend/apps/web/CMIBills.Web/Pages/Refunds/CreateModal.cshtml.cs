using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.Payment.Shared;
using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using CMIBills.Payment.Refunds;

namespace CMIBills.Payment.Web.Pages.Refunds
{
    public abstract class CreateModalModelBase : AbpPageModel
    {

        [BindProperty]
        public RefundCreateViewModel Refund { get; set; }

        protected IRefundsAppService _refundsAppService;

        public CreateModalModelBase(IRefundsAppService refundsAppService)
        {
            _refundsAppService = refundsAppService;

            Refund = new();
        }

        public virtual async Task OnGetAsync()
        {
            Refund = new RefundCreateViewModel();

            await Task.CompletedTask;
        }

        public virtual async Task<IActionResult> OnPostAsync()
        {

            await _refundsAppService.CreateAsync(ObjectMapper.Map<RefundCreateViewModel, RefundCreateDto>(Refund));
            return NoContent();
        }
    }

    public class RefundCreateViewModel : RefundCreateDto
    {
    }
}