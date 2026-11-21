using CMIBills.MerchantConfiguration.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using Volo.Abp.AspNetCore.Mvc.UI.Bootstrap.TagHelpers.Form;
using CMIBills.MerchantConfiguration.ActorPaymentMethods;
using CMIBills.MerchantConfiguration.Shared;

namespace CMIBills.MerchantConfiguration.Web.Pages.ActorPaymentMethods
{
    public abstract class IndexModelBase : AbpPageModel
    {
        public string? ActorIdFilter { get; set; }
        public string? PaymentMethodIdFilter { get; set; }
        [SelectItems(nameof(IsEnabledBoolFilterItems))]
        public string IsEnabledFilter { get; set; }

        public List<SelectListItem> IsEnabledBoolFilterItems { get; set; } =
            new List<SelectListItem>
            {
                new SelectListItem("", ""),
                new SelectListItem("Yes", "true"),
                new SelectListItem("No", "false"),
            };
        public string? ConfigurationFilter { get; set; }
        public decimal? FeesOverrideFilterMin { get; set; }

        public decimal? FeesOverrideFilterMax { get; set; }
        public string? LimitsOverrideFilter { get; set; }
        public PaymentFlowType? SupportedFlowsFilter { get; set; }

        protected IActorPaymentMethodsAppService _actorPaymentMethodsAppService;

        public IndexModelBase(IActorPaymentMethodsAppService actorPaymentMethodsAppService)
        {
            _actorPaymentMethodsAppService = actorPaymentMethodsAppService;
        }

        public virtual async Task OnGetAsync()
        {

            await Task.CompletedTask;
        }
    }
}