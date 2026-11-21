using CMIBills.MerchantConfiguration.Actors;
using CMIBills.MerchantConfiguration.ActorTypes;
using CMIBills.MerchantConfiguration.Shared;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using static CMIBills.MerchantConfiguration.Permissions.MerchantConfigurationPermissions;

namespace CMIBills.MerchantConfiguration.Web.Pages.Actors
{
    public abstract class EditModalModelBase : AbpPageModel
    {
        [HiddenInput]
        [BindProperty(SupportsGet = true)]
        public Guid Id { get; set; }

        [BindProperty]
        public ActorUpdateViewModel Actor { get; set; }
        public List<SelectListItem> ActorType { get; set; }


        protected IActorsAppService _actorsAppService;
        protected IActorTypesAppService _actorTypesAppService;


        public EditModalModelBase(IActorsAppService actorsAppService,
            IActorTypesAppService actorTypesAppService)
        {
            _actorsAppService = actorsAppService;
            _actorTypesAppService = actorTypesAppService;

            Actor = new();
        }

        public virtual async Task OnGetAsync()
        {
            var actor = await _actorsAppService.GetAsync(Id);
            Actor = ObjectMapper.Map<ActorDto, ActorUpdateViewModel>(actor);

            var query = await _actorTypesAppService.GetListAsync(new GetActorTypesInput());
            ActorType = query.Items
                .Select(t => new SelectListItem(t.Label, t.Id.ToString(), t.Id == actor.ActorTypeId))
                .ToList();

        }

        public virtual async Task<NoContentResult> OnPostAsync()
        {

            await _actorsAppService.UpdateAsync(Id, ObjectMapper.Map<ActorUpdateViewModel, ActorUpdateDto>(Actor));
            return NoContent();
        }
    }

    public class ActorUpdateViewModel : ActorUpdateDto
    {
    }
}