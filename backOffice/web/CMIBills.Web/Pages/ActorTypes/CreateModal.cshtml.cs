using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.MerchantConfiguration.Shared;
using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using CMIBills.MerchantConfiguration.ActorTypes;

namespace CMIBills.MerchantConfiguration.Web.Pages.ActorTypes
{
    public abstract class CreateModalModelBase : AbpPageModel
    {

        [BindProperty]
        public ActorTypeCreateViewModel ActorType { get; set; }

        protected IActorTypesAppService _actorTypesAppService;

        public CreateModalModelBase(IActorTypesAppService actorTypesAppService)
        {
            _actorTypesAppService = actorTypesAppService;

            ActorType = new();
        }

        public virtual async Task OnGetAsync()
        {
            ActorType = new ActorTypeCreateViewModel();

            await Task.CompletedTask;
        }

        public virtual async Task<IActionResult> OnPostAsync()
        {

            await _actorTypesAppService.CreateAsync(ObjectMapper.Map<ActorTypeCreateViewModel, ActorTypeCreateDto>(ActorType));
            return NoContent();
        }
    }

    public class ActorTypeCreateViewModel : ActorTypeCreateDto
    {
    }
}