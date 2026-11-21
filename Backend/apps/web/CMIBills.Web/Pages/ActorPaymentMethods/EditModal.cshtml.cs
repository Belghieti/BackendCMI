using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.MerchantConfiguration.Shared;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using CMIBills.MerchantConfiguration.ActorPaymentMethods;

namespace CMIBills.MerchantConfiguration.Web.Pages.ActorPaymentMethods
{
    public abstract class EditModalModelBase : AbpPageModel
    {
        [HiddenInput]
        [BindProperty(SupportsGet = true)]
        public Guid Id { get; set; }

        [BindProperty]
        public ActorPaymentMethodUpdateViewModel ActorPaymentMethod { get; set; }

        protected IActorPaymentMethodsAppService _actorPaymentMethodsAppService;

        public EditModalModelBase(IActorPaymentMethodsAppService actorPaymentMethodsAppService)
        {
            _actorPaymentMethodsAppService = actorPaymentMethodsAppService;

            ActorPaymentMethod = new();
        }

        public virtual async Task OnGetAsync()
        {
            var actorPaymentMethod = await _actorPaymentMethodsAppService.GetAsync(Id);
            ActorPaymentMethod = ObjectMapper.Map<ActorPaymentMethodDto, ActorPaymentMethodUpdateViewModel>(actorPaymentMethod);

        }

        public virtual async Task<NoContentResult> OnPostAsync()
        {

            await _actorPaymentMethodsAppService.UpdateAsync(Id, ObjectMapper.Map<ActorPaymentMethodUpdateViewModel, ActorPaymentMethodUpdateDto>(ActorPaymentMethod));
            return NoContent();
        }
    }

    public class ActorPaymentMethodUpdateViewModel : ActorPaymentMethodUpdateDto
    {
    }
}