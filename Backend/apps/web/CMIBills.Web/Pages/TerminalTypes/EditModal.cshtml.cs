using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.MerchantConfiguration.Shared;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using CMIBills.MerchantConfiguration.TerminalTypes;

namespace CMIBills.MerchantConfiguration.Web.Pages.TerminalTypes
{
    public abstract class EditModalModelBase : AbpPageModel
    {
        [HiddenInput]
        [BindProperty(SupportsGet = true)]
        public Guid Id { get; set; }

        [BindProperty]
        public TerminalTypeUpdateViewModel TerminalType { get; set; }

        protected ITerminalTypesAppService _terminalTypesAppService;

        public EditModalModelBase(ITerminalTypesAppService terminalTypesAppService)
        {
            _terminalTypesAppService = terminalTypesAppService;

            TerminalType = new();
        }

        public virtual async Task OnGetAsync()
        {
            var terminalType = await _terminalTypesAppService.GetAsync(Id);
            TerminalType = ObjectMapper.Map<TerminalTypeDto, TerminalTypeUpdateViewModel>(terminalType);

        }

        public virtual async Task<NoContentResult> OnPostAsync()
        {

            await _terminalTypesAppService.UpdateAsync(Id, ObjectMapper.Map<TerminalTypeUpdateViewModel, TerminalTypeUpdateDto>(TerminalType));
            return NoContent();
        }
    }

    public class TerminalTypeUpdateViewModel : TerminalTypeUpdateDto
    {
    }
}