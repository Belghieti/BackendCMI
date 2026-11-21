using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.MerchantConfiguration.Shared;
using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using CMIBills.MerchantConfiguration.ActorRelationTypes;

namespace CMIBills.MerchantConfiguration.Web.Pages.ActorRelationTypes
{
    public abstract class CreateModalModelBase : AbpPageModel
    {

        [BindProperty]
        public ActorRelationTypeCreateViewModel ActorRelationType { get; set; }

        protected IActorRelationTypesAppService _actorRelationTypesAppService;

        public CreateModalModelBase(IActorRelationTypesAppService actorRelationTypesAppService)
        {
            _actorRelationTypesAppService = actorRelationTypesAppService;

            ActorRelationType = new();
        }

        public virtual async Task OnGetAsync()
        {
            ActorRelationType = new ActorRelationTypeCreateViewModel();

            await Task.CompletedTask;
        }

        public virtual async Task<IActionResult> OnPostAsync()
        {

            await _actorRelationTypesAppService.CreateAsync(ObjectMapper.Map<ActorRelationTypeCreateViewModel, ActorRelationTypeCreateDto>(ActorRelationType));
            return NoContent();
        }
    }

    public class ActorRelationTypeCreateViewModel : ActorRelationTypeCreateDto
    {
    }
}