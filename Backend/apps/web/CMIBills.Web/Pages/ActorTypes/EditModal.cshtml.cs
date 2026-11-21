using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.MerchantConfiguration.Shared;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using CMIBills.MerchantConfiguration.ActorTypes;

namespace CMIBills.MerchantConfiguration.Web.Pages.ActorTypes
{
    public abstract class EditModalModelBase : AbpPageModel
    {
        [HiddenInput]
        [BindProperty(SupportsGet = true)]
        public Guid Id { get; set; }

        [BindProperty]
        public ActorTypeUpdateViewModel ActorType { get; set; }

        protected IActorTypesAppService _actorTypesAppService;

        public EditModalModelBase(IActorTypesAppService actorTypesAppService)
        {
            _actorTypesAppService = actorTypesAppService;

            ActorType = new();
        }

        public virtual async Task OnGetAsync()
        {
            var actorType = await _actorTypesAppService.GetAsync(Id);
            ActorType = ObjectMapper.Map<ActorTypeDto, ActorTypeUpdateViewModel>(actorType);

        }

        public virtual async Task<NoContentResult> OnPostAsync()
        {

            await _actorTypesAppService.UpdateAsync(Id, ObjectMapper.Map<ActorTypeUpdateViewModel, ActorTypeUpdateDto>(ActorType));
            return NoContent();
        }
    }

    public class ActorTypeUpdateViewModel : ActorTypeUpdateDto
    {
    }
}