using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.MerchantConfiguration.Shared;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using CMIBills.MerchantConfiguration.BillGroups;

namespace CMIBills.MerchantConfiguration.Web.Pages.BillGroups
{
    public abstract class EditModalModelBase : AbpPageModel
    {
        [HiddenInput]
        [BindProperty(SupportsGet = true)]
        public int Id { get; set; }

        [BindProperty]
        public BillGroupUpdateViewModel BillGroup { get; set; }

        protected IBillGroupsAppService _billGroupsAppService;

        public EditModalModelBase(IBillGroupsAppService billGroupsAppService)
        {
            _billGroupsAppService = billGroupsAppService;

            BillGroup = new();
        }

        public virtual async Task OnGetAsync()
        {
            var billGroup = await _billGroupsAppService.GetAsync(Id);
            BillGroup = ObjectMapper.Map<BillGroupDto, BillGroupUpdateViewModel>(billGroup);

        }

        public virtual async Task<NoContentResult> OnPostAsync()
        {

            await _billGroupsAppService.UpdateAsync(Id, ObjectMapper.Map<BillGroupUpdateViewModel, BillGroupUpdateDto>(BillGroup));
            return NoContent();
        }
    }

    public class BillGroupUpdateViewModel : BillGroupUpdateDto
    {
    }
}