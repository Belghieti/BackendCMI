using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.MerchantConfiguration.Shared;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using CMIBills.MerchantConfiguration.TerminalOperatingSystems;

namespace CMIBills.MerchantConfiguration.Web.Pages.TerminalOperatingSystems
{
    public abstract class EditModalModelBase : AbpPageModel
    {
        [HiddenInput]
        [BindProperty(SupportsGet = true)]
        public Guid Id { get; set; }

        [BindProperty]
        public TerminalOperatingSystemUpdateViewModel TerminalOperatingSystem { get; set; }

        protected ITerminalOperatingSystemsAppService _terminalOperatingSystemsAppService;

        public EditModalModelBase(ITerminalOperatingSystemsAppService terminalOperatingSystemsAppService)
        {
            _terminalOperatingSystemsAppService = terminalOperatingSystemsAppService;

            TerminalOperatingSystem = new();
        }

        public virtual async Task OnGetAsync()
        {
            var terminalOperatingSystem = await _terminalOperatingSystemsAppService.GetAsync(Id);
            TerminalOperatingSystem = ObjectMapper.Map<TerminalOperatingSystemDto, TerminalOperatingSystemUpdateViewModel>(terminalOperatingSystem);

        }

        public virtual async Task<NoContentResult> OnPostAsync()
        {

            await _terminalOperatingSystemsAppService.UpdateAsync(Id, ObjectMapper.Map<TerminalOperatingSystemUpdateViewModel, TerminalOperatingSystemUpdateDto>(TerminalOperatingSystem));
            return NoContent();
        }
    }

    public class TerminalOperatingSystemUpdateViewModel : TerminalOperatingSystemUpdateDto
    {
    }
}