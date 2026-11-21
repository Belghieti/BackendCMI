using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.Payment.Shared;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using CMIBills.Payment.Receipts;

namespace CMIBills.Payment.Web.Pages.Receipts
{
    public abstract class EditModalModelBase : AbpPageModel
    {
        [HiddenInput]
        [BindProperty(SupportsGet = true)]
        public Guid Id { get; set; }

        [BindProperty]
        public ReceiptUpdateViewModel Receipt { get; set; }

        protected IReceiptsAppService _receiptsAppService;

        public EditModalModelBase(IReceiptsAppService receiptsAppService)
        {
            _receiptsAppService = receiptsAppService;

            Receipt = new();
        }

        public virtual async Task OnGetAsync()
        {
            var receipt = await _receiptsAppService.GetAsync(Id);
            Receipt = ObjectMapper.Map<ReceiptDto, ReceiptUpdateViewModel>(receipt);

        }

        public virtual async Task<NoContentResult> OnPostAsync()
        {

            await _receiptsAppService.UpdateAsync(Id, ObjectMapper.Map<ReceiptUpdateViewModel, ReceiptUpdateDto>(Receipt));
            return NoContent();
        }
    }

    public class ReceiptUpdateViewModel : ReceiptUpdateDto
    {
    }
}