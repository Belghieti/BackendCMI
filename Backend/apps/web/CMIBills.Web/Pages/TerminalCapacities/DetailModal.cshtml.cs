using CMIBills.MerchantConfiguration.TerminalCapacities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;

namespace CMIBills.MerchantConfiguration.Web.Pages.TerminalCapacities
{
    public class DetailModalModelBase : AbpPageModel
    {
        [HiddenInput]
        [BindProperty(SupportsGet = true)]
        public Guid Id { get; set; }

        private readonly ITerminalCapacitiesAppService _terminalCapacitiesAppService;

        public TerminalCapacityDto terminalCapacity { get; set; }

        public DetailModalModelBase(ITerminalCapacitiesAppService terminalCapacitiesAppService)
        {
            _terminalCapacitiesAppService = terminalCapacitiesAppService;
        }

        public async Task OnGetAsync(Guid id)
        {
            terminalCapacity = await _terminalCapacitiesAppService.GetAsync(id);
        }
    }
}
