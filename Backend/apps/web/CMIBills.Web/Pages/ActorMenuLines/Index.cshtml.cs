using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using Volo.Abp.AspNetCore.Mvc.UI.Bootstrap.TagHelpers.Form;
using CMIBills.MerchantConfiguration.ActorMenuLines;
using CMIBills.MerchantConfiguration.Enums;

namespace CMIBills.MerchantConfiguration.Web.Pages.ActorMenuLines
{
    public abstract class IndexModelBase : AbpPageModel
    {
        public string? ActorIdFilter { get; set; }
        public int? MenuLineIdFilter { get; set; }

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

        protected IActorMenuLinesAppService _actorMenuLinesAppService;

        public IndexModelBase(IActorMenuLinesAppService actorMenuLinesAppService)
        {
            _actorMenuLinesAppService = actorMenuLinesAppService;
        }

        public virtual async Task OnGetAsync()
        {
            await Task.CompletedTask;
        }
    }
}
