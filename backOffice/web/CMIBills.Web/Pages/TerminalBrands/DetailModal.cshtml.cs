using CMIBills.MerchantConfiguration.Operators;
using CMIBills.MerchantConfiguration.TerminalBrands;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;

namespace CMIBills.MerchantConfiguration.Web.Pages.TerminalBrands
{
    public class DetailModalModelBase : AbpPageModel
    {
        [HiddenInput]
        [BindProperty(SupportsGet = true)]
        public Guid Id { get; set; }

        private readonly ITerminalBrandsAppService _terminalBrandsAppService;

        public TerminalBrandDto terminalBrand { get; set; }

        public DetailModalModelBase(ITerminalBrandsAppService terminalBrandsAppService)
        {
            _terminalBrandsAppService = terminalBrandsAppService;
        }

        public async Task OnGetAsync(Guid id)
        {
            terminalBrand = await _terminalBrandsAppService.GetAsync(id);
        }
    }
}
