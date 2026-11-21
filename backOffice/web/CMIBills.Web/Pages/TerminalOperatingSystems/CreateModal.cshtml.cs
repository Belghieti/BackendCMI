using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.MerchantConfiguration.Shared;
using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using CMIBills.MerchantConfiguration.TerminalOperatingSystems;

namespace CMIBills.MerchantConfiguration.Web.Pages.TerminalOperatingSystems
{
    public abstract class CreateModalModelBase : AbpPageModel
    {

        [BindProperty]
        public TerminalOperatingSystemCreateViewModel TerminalOperatingSystem { get; set; }

        protected ITerminalOperatingSystemsAppService _terminalOperatingSystemsAppService;

        public CreateModalModelBase(ITerminalOperatingSystemsAppService terminalOperatingSystemsAppService)
        {
            _terminalOperatingSystemsAppService = terminalOperatingSystemsAppService;

            TerminalOperatingSystem = new();
        }

        public virtual async Task OnGetAsync()
        {
            TerminalOperatingSystem = new TerminalOperatingSystemCreateViewModel();

            await Task.CompletedTask;
        }

        public virtual async Task<IActionResult> OnPostAsync()
        {

            await _terminalOperatingSystemsAppService.CreateAsync(ObjectMapper.Map<TerminalOperatingSystemCreateViewModel, TerminalOperatingSystemCreateDto>(TerminalOperatingSystem));
            return NoContent();
        }
    }

    public class TerminalOperatingSystemCreateViewModel : TerminalOperatingSystemCreateDto
    {
    }
}