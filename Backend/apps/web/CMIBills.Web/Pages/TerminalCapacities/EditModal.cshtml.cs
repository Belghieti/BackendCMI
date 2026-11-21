using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.MerchantConfiguration.Shared;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using CMIBills.MerchantConfiguration.TerminalCapacities;

namespace CMIBills.MerchantConfiguration.Web.Pages.TerminalCapacities
{
    public abstract class EditModalModelBase : AbpPageModel
    {
        [HiddenInput]
        [BindProperty(SupportsGet = true)]
        public Guid Id { get; set; }

        [BindProperty]
        public TerminalCapacityUpdateViewModel TerminalCapacity { get; set; }

        protected ITerminalCapacitiesAppService _terminalCapacitiesAppService;

        public EditModalModelBase(ITerminalCapacitiesAppService terminalCapacitiesAppService)
        {
            _terminalCapacitiesAppService = terminalCapacitiesAppService;

            TerminalCapacity = new();
        }

        public virtual async Task OnGetAsync()
        {
            var terminalCapacity = await _terminalCapacitiesAppService.GetAsync(Id);
            TerminalCapacity = ObjectMapper.Map<TerminalCapacityDto, TerminalCapacityUpdateViewModel>(terminalCapacity);

        }

        public virtual async Task<NoContentResult> OnPostAsync()
        {

            await _terminalCapacitiesAppService.UpdateAsync(Id, ObjectMapper.Map<TerminalCapacityUpdateViewModel, TerminalCapacityUpdateDto>(TerminalCapacity));
            return NoContent();
        }
    }

    public class TerminalCapacityUpdateViewModel : TerminalCapacityUpdateDto
    {
    }
}