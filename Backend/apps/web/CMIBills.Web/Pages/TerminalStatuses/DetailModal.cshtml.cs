using CMIBills.MerchantConfiguration.TerminalStatuses;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;

namespace CMIBills.MerchantConfiguration.Web.Pages.TerminalStatuses
{
    public class DetailModalModelBase : AbpPageModel
    {
        [HiddenInput]
        [BindProperty(SupportsGet = true)]
        public Guid Id { get; set; }

        private readonly ITerminalStatusesAppService _terminalStatusesAppService;

        public TerminalStatusDto terminalstatus { get; set; }

        public DetailModalModelBase(ITerminalStatusesAppService terminalStatusesAppService)
        {
            _terminalStatusesAppService = terminalStatusesAppService;
        }

        public async Task OnGetAsync(Guid id)
        {
            terminalstatus = await _terminalStatusesAppService.GetAsync(id);
        }
    }
}
