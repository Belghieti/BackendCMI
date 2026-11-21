using CMIBills.MerchantConfiguration.Operators;
using CMIBills.MerchantConfiguration.TerminalTypes;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;

namespace CMIBills.MerchantConfiguration.Web.Pages.TerminalTypes
{
    public class DetailModalModelBase : AbpPageModel
    {
        [HiddenInput]
        [BindProperty(SupportsGet = true)]
        public Guid Id { get; set; }

        private readonly ITerminalTypesAppService _terminalTypesAppService;

        public TerminalTypeDto terminaltype { get; set; }

        public DetailModalModelBase(ITerminalTypesAppService terminalTypesAppService)
        {
            _terminalTypesAppService = terminalTypesAppService;
        }

        public async Task OnGetAsync(Guid id)
        {
            terminaltype = await _terminalTypesAppService.GetAsync(id);
        }
    }
}
