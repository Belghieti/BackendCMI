using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.MerchantConfiguration.Shared;
using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using CMIBills.MerchantConfiguration.BillGroups;

namespace CMIBills.MerchantConfiguration.Web.Pages.BillGroups
{
    public abstract class CreateModalModelBase : AbpPageModel
    {

        [BindProperty]
        public BillGroupCreateViewModel BillGroup { get; set; }

        protected IBillGroupsAppService _billGroupsAppService;

        public CreateModalModelBase(IBillGroupsAppService billGroupsAppService)
        {
            _billGroupsAppService = billGroupsAppService;

            BillGroup = new();
        }

        public virtual async Task OnGetAsync()
        {
            BillGroup = new BillGroupCreateViewModel();

            await Task.CompletedTask;
        }

        public virtual async Task<IActionResult> OnPostAsync()
        {

            await _billGroupsAppService.CreateAsync(ObjectMapper.Map<BillGroupCreateViewModel, BillGroupCreateDto>(BillGroup));
            return NoContent();
        }
    }

    public class BillGroupCreateViewModel : BillGroupCreateDto
    {
    }
}