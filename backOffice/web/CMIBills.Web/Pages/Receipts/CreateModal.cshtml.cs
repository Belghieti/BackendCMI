using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.Payment.Shared;
using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using CMIBills.Payment.Receipts;

namespace CMIBills.Payment.Web.Pages.Receipts
{
    public abstract class CreateModalModelBase : AbpPageModel
    {

        [BindProperty]
        public ReceiptCreateViewModel Receipt { get; set; }

        protected IReceiptsAppService _receiptsAppService;

        public CreateModalModelBase(IReceiptsAppService receiptsAppService)
        {
            _receiptsAppService = receiptsAppService;

            Receipt = new();
        }

        public virtual async Task OnGetAsync()
        {
            Receipt = new ReceiptCreateViewModel();

            await Task.CompletedTask;
        }

        public virtual async Task<IActionResult> OnPostAsync()
        {

            await _receiptsAppService.CreateAsync(ObjectMapper.Map<ReceiptCreateViewModel, ReceiptCreateDto>(Receipt));
            return NoContent();
        }
    }

    public class ReceiptCreateViewModel : ReceiptCreateDto
    {
    }
}