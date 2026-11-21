using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.MerchantConfiguration.Shared;
using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using CMIBills.MerchantConfiguration.TerminalStatuses;

namespace CMIBills.MerchantConfiguration.Web.Pages.TerminalStatuses
{
    public abstract class CreateModalModelBase : AbpPageModel
    {

        [BindProperty]
        public TerminalStatusCreateViewModel TerminalStatus { get; set; }

        protected ITerminalStatusesAppService _terminalStatusesAppService;

        public CreateModalModelBase(ITerminalStatusesAppService terminalStatusesAppService)
        {
            _terminalStatusesAppService = terminalStatusesAppService;

            TerminalStatus = new();
        }

        public virtual async Task OnGetAsync()
        {
            TerminalStatus = new TerminalStatusCreateViewModel();

            await Task.CompletedTask;
        }

        public virtual async Task<IActionResult> OnPostAsync()
        {

            await _terminalStatusesAppService.CreateAsync(ObjectMapper.Map<TerminalStatusCreateViewModel, TerminalStatusCreateDto>(TerminalStatus));
            return NoContent();
        }
    }

    public class TerminalStatusCreateViewModel : TerminalStatusCreateDto
    {
    }
}