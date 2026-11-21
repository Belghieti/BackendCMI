using CMIBills.MerchantConfiguration.Operators;
using CMIBills.MerchantConfiguration.TerminalBrands;
using CMIBills.MerchantConfiguration.TerminalModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using static CMIBills.MerchantConfiguration.Permissions.MerchantConfigurationPermissions;

namespace CMIBills.MerchantConfiguration.Web.Pages.TerminalModels
{
    public class DetailModalModelBase : AbpPageModel
    {
        [HiddenInput]
        [BindProperty(SupportsGet = true)]
        public Guid Id { get; set; }
        public string terminalBrandName { get; set; }

        private readonly ITerminalModelsAppService _terminalModelsAppService;
        private readonly ITerminalBrandsAppService _terminalBrandsAppService;

        public TerminalModelDto TerminalModel { get; set; }

        public DetailModalModelBase(ITerminalModelsAppService terminalModelsAppService,
            ITerminalBrandsAppService terminalBrandsAppService)
        {
            _terminalModelsAppService = terminalModelsAppService;
            _terminalBrandsAppService = terminalBrandsAppService;
        }

        public async Task OnGetAsync(Guid id)
        {
            TerminalModel = await _terminalModelsAppService.GetAsync(id);
            var callserve = await _terminalBrandsAppService.GetListAsync(new GetTerminalBrandsInput());

            terminalBrandName = callserve.Items
                .FirstOrDefault(t => t.Id == TerminalModel.TerminalBrandId)?.Name ?? "N/A";
        }
    }
}
