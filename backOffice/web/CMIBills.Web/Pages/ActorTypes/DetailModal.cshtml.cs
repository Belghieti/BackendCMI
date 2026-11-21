using CMIBills.MerchantConfiguration.Actors;
using CMIBills.MerchantConfiguration.ActorTypes;
using CMIBills.MerchantConfiguration.Operators;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;

namespace CMIBills.MerchantConfiguration.Web.Pages.ActorTypes
{
    public class DetailModalModelBase : AbpPageModel
    {
        [HiddenInput]
        [BindProperty(SupportsGet = true)]
        public Guid Id { get; set; }
        private readonly IActorTypesAppService _actorTypesAppService;
        public ActorTypeDto Actortype { get; set; }

        public DetailModalModelBase(IActorTypesAppService actorTypesAppService)
        {
            _actorTypesAppService = actorTypesAppService;
        }

        public async Task OnGetAsync(Guid id)
        {
            Actortype = await _actorTypesAppService.GetAsync(id);
        }
    }
}
