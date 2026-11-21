using CMIBills.MerchantConfiguration.ActorTypes;
using CMIBills.MerchantConfiguration.PdvTypes;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;

namespace CMIBills.MerchantConfiguration.Web.Pages.PdvTypes
{
    public class DetailModalModelBase : AbpPageModel
    {
        [HiddenInput]
        [BindProperty(SupportsGet = true)]
        public Guid Id { get; set; }
        private readonly IPdvTypesAppService _pdvTypesAppService;
        public PdvTypeDto PdvType { get; set; }

        public DetailModalModelBase(IPdvTypesAppService pdvTypesAppService)
        {
            _pdvTypesAppService = pdvTypesAppService;
        }

        public async Task OnGetAsync(Guid id)
        {
            PdvType = await _pdvTypesAppService.GetAsync(id);
        }
    }
}
