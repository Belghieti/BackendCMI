using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.Creances.Shared;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using CMIBills.Creances.Bills;

namespace CMIBills.Creances.Web.Pages.Bills
{
    public abstract class EditModalModelBase : AbpPageModel
    {
        [HiddenInput]
        [BindProperty(SupportsGet = true)]
        public Guid Id { get; set; }

        [BindProperty]
        public BillUpdateViewModel Bill { get; set; }

        protected IBillsAppService _billsAppService;

        public EditModalModelBase(IBillsAppService billsAppService)
        {
            _billsAppService = billsAppService;

            Bill = new();
        }

        public virtual async Task OnGetAsync()
        {
            var bill = await _billsAppService.GetAsync(Id);
            Bill = ObjectMapper.Map<BillDto, BillUpdateViewModel>(bill);

        }

        public virtual async Task<NoContentResult> OnPostAsync()
        {

            await _billsAppService.UpdateAsync(Id, ObjectMapper.Map<BillUpdateViewModel, BillUpdateDto>(Bill));
            return NoContent();
        }
    }

    public class BillUpdateViewModel : BillUpdateDto
    {
    }
}