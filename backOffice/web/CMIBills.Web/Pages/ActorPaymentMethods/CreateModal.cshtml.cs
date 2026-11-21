using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.MerchantConfiguration.Shared;
using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using CMIBills.MerchantConfiguration.ActorPaymentMethods;

namespace CMIBills.MerchantConfiguration.Web.Pages.ActorPaymentMethods
{
    public abstract class CreateModalModelBase : AbpPageModel
    {

        [BindProperty]
        public ActorPaymentMethodCreateViewModel ActorPaymentMethod { get; set; }

        protected IActorPaymentMethodsAppService _actorPaymentMethodsAppService;

        public CreateModalModelBase(IActorPaymentMethodsAppService actorPaymentMethodsAppService)
        {
            _actorPaymentMethodsAppService = actorPaymentMethodsAppService;

            ActorPaymentMethod = new();
        }

        public virtual async Task OnGetAsync()
        {
            ActorPaymentMethod = new ActorPaymentMethodCreateViewModel();

            await Task.CompletedTask;
        }

        public virtual async Task<IActionResult> OnPostAsync()
        {

            await _actorPaymentMethodsAppService.CreateAsync(ObjectMapper.Map<ActorPaymentMethodCreateViewModel, ActorPaymentMethodCreateDto>(ActorPaymentMethod));
            return NoContent();
        }
    }

    public class ActorPaymentMethodCreateViewModel : ActorPaymentMethodCreateDto
    {
    }
}