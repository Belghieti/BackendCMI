using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.Payment.Shared;
using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using CMIBills.Payment.ActorPaymentModes;

namespace CMIBills.Payment.Web.Pages.ActorPaymentModes
{
    public abstract class CreateModalModelBase : AbpPageModel
    {

        [BindProperty]
        public ActorPaymentModeCreateViewModel ActorPaymentMode { get; set; }

        protected IActorPaymentModesAppService _actorPaymentModesAppService;

        public CreateModalModelBase(IActorPaymentModesAppService actorPaymentModesAppService)
        {
            _actorPaymentModesAppService = actorPaymentModesAppService;

            ActorPaymentMode = new();
        }

        public virtual async Task OnGetAsync()
        {
            ActorPaymentMode = new ActorPaymentModeCreateViewModel();

            await Task.CompletedTask;
        }

        public virtual async Task<IActionResult> OnPostAsync()
        {

            await _actorPaymentModesAppService.CreateAsync(ObjectMapper.Map<ActorPaymentModeCreateViewModel, ActorPaymentModeCreateDto>(ActorPaymentMode));
            return NoContent();
        }
    }

    public class ActorPaymentModeCreateViewModel : ActorPaymentModeCreateDto
    {
    }
}