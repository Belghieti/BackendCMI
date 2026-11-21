using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.MerchantConfiguration.Shared;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using CMIBills.MerchantConfiguration.ActorRelations;

namespace CMIBills.MerchantConfiguration.Web.Pages.ActorRelations
{
    public abstract class EditModalModelBase : AbpPageModel
    {
        [HiddenInput]
        [BindProperty(SupportsGet = true)]
        public Guid Id { get; set; }

        [BindProperty]
        public ActorRelationUpdateViewModel ActorRelation { get; set; }

        protected IActorRelationsAppService _actorRelationsAppService;

        public EditModalModelBase(IActorRelationsAppService actorRelationsAppService)
        {
            _actorRelationsAppService = actorRelationsAppService;

            ActorRelation = new();
        }

        public virtual async Task OnGetAsync()
        {
            var actorRelation = await _actorRelationsAppService.GetAsync(Id);
            ActorRelation = ObjectMapper.Map<ActorRelationDto, ActorRelationUpdateViewModel>(actorRelation);

        }

        public virtual async Task<NoContentResult> OnPostAsync()
        {

            await _actorRelationsAppService.UpdateAsync(Id, ObjectMapper.Map<ActorRelationUpdateViewModel, ActorRelationUpdateDto>(ActorRelation));
            return NoContent();
        }
    }

    public class ActorRelationUpdateViewModel : ActorRelationUpdateDto
    {
    }
}