using CMIBills.Payment.Enums.Actors;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using Volo.Abp.AspNetCore.Mvc.UI.Bootstrap.TagHelpers.Form;
using CMIBills.Payment.ActorPaymentModes;
using CMIBills.Payment.Shared;

namespace CMIBills.Payment.Web.Pages.ActorPaymentModes
{
    public abstract class IndexModelBase : AbpPageModel
    {
        public string? ActorIdFilter { get; set; }
        public int? PaymentModeIdFilterMin { get; set; }

        public int? PaymentModeIdFilterMax { get; set; }
        [SelectItems(nameof(IsEnabledBoolFilterItems))]
        public string IsEnabledFilter { get; set; }

        public List<SelectListItem> IsEnabledBoolFilterItems { get; set; } =
            new List<SelectListItem>
            {
                new SelectListItem("", ""),
                new SelectListItem("Yes", "true"),
                new SelectListItem("No", "false"),
            };
        public ActorType? ActorTypeFilter { get; set; }
        public string? ActorTypeIdFilter { get; set; }

        protected IActorPaymentModesAppService _actorPaymentModesAppService;

        public IndexModelBase(IActorPaymentModesAppService actorPaymentModesAppService)
        {
            _actorPaymentModesAppService = actorPaymentModesAppService;
        }

        public virtual async Task OnGetAsync()
        {

            await Task.CompletedTask;
        }
    }
}