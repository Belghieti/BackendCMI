using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.Payment.Shared;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using CMIBills.Payment.ActorPaymentModes;

namespace CMIBills.Payment.Web.Pages.ActorPaymentModes
{
    public abstract class EditModalModelBase : AbpPageModel
    {
        [HiddenInput]
        [BindProperty(SupportsGet = true)]
        public Guid Id { get; set; }

        [BindProperty]
        public ActorPaymentModeUpdateViewModel ActorPaymentMode { get; set; }

        protected IActorPaymentModesAppService _actorPaymentModesAppService;

        public EditModalModelBase(IActorPaymentModesAppService actorPaymentModesAppService)
        {
            _actorPaymentModesAppService = actorPaymentModesAppService;

            ActorPaymentMode = new();
        }

        public virtual async Task OnGetAsync()
        {
            var actorPaymentMode = await _actorPaymentModesAppService.GetAsync(Id);
            ActorPaymentMode = ObjectMapper.Map<ActorPaymentModeDto, ActorPaymentModeUpdateViewModel>(actorPaymentMode);

        }

        public virtual async Task<NoContentResult> OnPostAsync()
        {

            await _actorPaymentModesAppService.UpdateAsync(Id, ObjectMapper.Map<ActorPaymentModeUpdateViewModel, ActorPaymentModeUpdateDto>(ActorPaymentMode));
            return NoContent();
        }
    }

    public class ActorPaymentModeUpdateViewModel : ActorPaymentModeUpdateDto
    {
    }
}