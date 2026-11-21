using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.MerchantConfiguration.Shared;
using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using CMIBills.MerchantConfiguration.TerminalCapacities;

namespace CMIBills.MerchantConfiguration.Web.Pages.TerminalCapacities
{
    public abstract class CreateModalModelBase : AbpPageModel
    {

        [BindProperty]
        public TerminalCapacityCreateViewModel TerminalCapacity { get; set; }

        protected ITerminalCapacitiesAppService _terminalCapacitiesAppService;

        public CreateModalModelBase(ITerminalCapacitiesAppService terminalCapacitiesAppService)
        {
            _terminalCapacitiesAppService = terminalCapacitiesAppService;

            TerminalCapacity = new();
        }

        public virtual async Task OnGetAsync()
        {
            TerminalCapacity = new TerminalCapacityCreateViewModel();

            await Task.CompletedTask;
        }

        public virtual async Task<IActionResult> OnPostAsync()
        {

            await _terminalCapacitiesAppService.CreateAsync(ObjectMapper.Map<TerminalCapacityCreateViewModel, TerminalCapacityCreateDto>(TerminalCapacity));
            return NoContent();
        }
    }

    public class TerminalCapacityCreateViewModel : TerminalCapacityCreateDto
    {
    }
}