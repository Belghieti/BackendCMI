using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.MerchantConfiguration.Shared;
using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using CMIBills.MerchantConfiguration.TerminalTypes;

namespace CMIBills.MerchantConfiguration.Web.Pages.TerminalTypes
{
    public abstract class CreateModalModelBase : AbpPageModel
    {

        [BindProperty]
        public TerminalTypeCreateViewModel TerminalType { get; set; }

        protected ITerminalTypesAppService _terminalTypesAppService;

        public CreateModalModelBase(ITerminalTypesAppService terminalTypesAppService)
        {
            _terminalTypesAppService = terminalTypesAppService;

            TerminalType = new();
        }

        public virtual async Task OnGetAsync()
        {
            TerminalType = new TerminalTypeCreateViewModel();

            await Task.CompletedTask;
        }

        public virtual async Task<IActionResult> OnPostAsync()
        {

            await _terminalTypesAppService.CreateAsync(ObjectMapper.Map<TerminalTypeCreateViewModel, TerminalTypeCreateDto>(TerminalType));
            return NoContent();
        }
    }

    public class TerminalTypeCreateViewModel : TerminalTypeCreateDto
    {
    }
}