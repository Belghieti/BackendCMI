using CMIBills.MerchantConfiguration.Operators;
using CMIBills.MerchantConfiguration.TerminalBrands;
using CMIBills.MerchantConfiguration.TerminalModels;
using CMIBills.MerchantConfiguration.TerminalOperatingSystems;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;

namespace CMIBills.MerchantConfiguration.Web.Pages.TerminalOperatingSystems
{
    public class DetailModalModelBase : AbpPageModel
    {
        [HiddenInput]
        [BindProperty(SupportsGet = true)]
        public Guid Id { get; set; }

        public TerminalOperatingSystemDto TerminalOpSys { get; set; }

        private readonly ITerminalOperatingSystemsAppService _terminalOpSysAppService;

        public DetailModalModelBase(ITerminalOperatingSystemsAppService terminalOpSysAppService)
        {
            _terminalOpSysAppService = terminalOpSysAppService;
        }

        public async Task OnGetAsync(Guid id)
        {
            TerminalOpSys = await _terminalOpSysAppService.GetAsync(id);
        }
    }
}
