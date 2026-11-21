using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.MerchantConfiguration.Shared;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using CMIBills.MerchantConfiguration.ActorRelationTypes;

namespace CMIBills.MerchantConfiguration.Web.Pages.ActorRelationTypes
{
    public abstract class EditModalModelBase : AbpPageModel
    {
        [HiddenInput]
        [BindProperty(SupportsGet = true)]
        public Guid Id { get; set; }

        [BindProperty]
        public ActorRelationTypeUpdateViewModel ActorRelationType { get; set; }

        protected IActorRelationTypesAppService _actorRelationTypesAppService;

        public EditModalModelBase(IActorRelationTypesAppService actorRelationTypesAppService)
        {
            _actorRelationTypesAppService = actorRelationTypesAppService;

            ActorRelationType = new();
        }

        public virtual async Task OnGetAsync()
        {
            var actorRelationType = await _actorRelationTypesAppService.GetAsync(Id);
            ActorRelationType = ObjectMapper.Map<ActorRelationTypeDto, ActorRelationTypeUpdateViewModel>(actorRelationType);

        }

        public virtual async Task<NoContentResult> OnPostAsync()
        {

            await _actorRelationTypesAppService.UpdateAsync(Id, ObjectMapper.Map<ActorRelationTypeUpdateViewModel, ActorRelationTypeUpdateDto>(ActorRelationType));
            return NoContent();
        }
    }

    public class ActorRelationTypeUpdateViewModel : ActorRelationTypeUpdateDto
    {
    }
}