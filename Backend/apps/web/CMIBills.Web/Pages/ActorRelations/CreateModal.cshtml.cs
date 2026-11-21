using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.MerchantConfiguration.Shared;
using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using CMIBills.MerchantConfiguration.ActorRelations;

namespace CMIBills.MerchantConfiguration.Web.Pages.ActorRelations
{
    public abstract class CreateModalModelBase : AbpPageModel
    {

        [BindProperty]
        public ActorRelationCreateViewModel ActorRelation { get; set; }

        protected IActorRelationsAppService _actorRelationsAppService;

        public CreateModalModelBase(IActorRelationsAppService actorRelationsAppService)
        {
            _actorRelationsAppService = actorRelationsAppService;

            ActorRelation = new();
        }

        public virtual async Task OnGetAsync()
        {
            ActorRelation = new ActorRelationCreateViewModel();

            await Task.CompletedTask;
        }

        public virtual async Task<IActionResult> OnPostAsync()
        {

            await _actorRelationsAppService.CreateAsync(ObjectMapper.Map<ActorRelationCreateViewModel, ActorRelationCreateDto>(ActorRelation));
            return NoContent();
        }
    }

    public class ActorRelationCreateViewModel : ActorRelationCreateDto
    {
    }
}