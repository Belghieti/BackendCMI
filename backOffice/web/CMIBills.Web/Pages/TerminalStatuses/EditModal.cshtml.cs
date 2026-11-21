using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.MerchantConfiguration.Shared;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using CMIBills.MerchantConfiguration.TerminalStatuses;

namespace CMIBills.MerchantConfiguration.Web.Pages.TerminalStatuses
{
    public abstract class EditModalModelBase : AbpPageModel
    {
        [HiddenInput]
        [BindProperty(SupportsGet = true)]
        public Guid Id { get; set; }

        [BindProperty]
        public TerminalStatusUpdateViewModel TerminalStatus { get; set; }

        protected ITerminalStatusesAppService _terminalStatusesAppService;

        public EditModalModelBase(ITerminalStatusesAppService terminalStatusesAppService)
        {
            _terminalStatusesAppService = terminalStatusesAppService;

            TerminalStatus = new();
        }

        public virtual async Task OnGetAsync()
        {
            var terminalStatus = await _terminalStatusesAppService.GetAsync(Id);
            TerminalStatus = ObjectMapper.Map<TerminalStatusDto, TerminalStatusUpdateViewModel>(terminalStatus);

        }

        public virtual async Task<NoContentResult> OnPostAsync()
        {

            await _terminalStatusesAppService.UpdateAsync(Id, ObjectMapper.Map<TerminalStatusUpdateViewModel, TerminalStatusUpdateDto>(TerminalStatus));
            return NoContent();
        }
    }

    public class TerminalStatusUpdateViewModel : TerminalStatusUpdateDto
    {
    }
}