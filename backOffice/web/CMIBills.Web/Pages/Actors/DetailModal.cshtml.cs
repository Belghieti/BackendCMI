using CMIBills.MerchantConfiguration.Actors;
using CMIBills.MerchantConfiguration.ActorTypes;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using static CMIBills.MerchantConfiguration.Permissions.MerchantConfigurationPermissions;

namespace CMIBills.MerchantConfiguration.Web.Pages.Actors
{
    public class DetailModalModelBase : AbpPageModel
    {
        [HiddenInput]
        [BindProperty(SupportsGet = true)]
        public Guid Id { get; set; }
        public ActorDto Actor { get; set; }
        public string ActorTypeName { get; set; }

        private readonly IActorsAppService _actorsAppService;
        private readonly IActorTypesAppService _actorTypesAppService;
        

        public DetailModalModelBase(IActorsAppService actorsAppService, IActorTypesAppService actorTypesAppService)
        {
            _actorsAppService = actorsAppService;
            _actorTypesAppService = actorTypesAppService;
        }

        public async Task OnGetAsync(Guid id)
        {
            Actor = await _actorsAppService.GetAsync(id);

            var actorTypes = await _actorTypesAppService.GetListAsync(new GetActorTypesInput());

            ActorTypeName = actorTypes.Items
                .FirstOrDefault(t => t.Id == Actor.ActorTypeId)?.Label ?? "N/A";

        }
    }
}
