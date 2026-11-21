using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using Volo.Abp.AspNetCore.Mvc.UI.Bootstrap.TagHelpers.Form;
using CMIBills.MerchantConfiguration.ActorRelations;
using CMIBills.MerchantConfiguration.Shared;

namespace CMIBills.MerchantConfiguration.Web.Pages.ActorRelations
{
    public abstract class IndexModelBase : AbpPageModel
    {
        public string? FromActorIdFilter { get; set; }
        public string? ToActorIdFilter { get; set; }
        public string? RelationTypeIdFilter { get; set; }
        [SelectItems(nameof(IsActiveBoolFilterItems))]
        public string IsActiveFilter { get; set; }

        public List<SelectListItem> IsActiveBoolFilterItems { get; set; } =
            new List<SelectListItem>
            {
                new SelectListItem("", ""),
                new SelectListItem("Yes", "true"),
                new SelectListItem("No", "false"),
            };
        public DateTime? ValidFromFilterMin { get; set; }

        public DateTime? ValidFromFilterMax { get; set; }
        public DateTime? ValidUntilFilterMin { get; set; }

        public DateTime? ValidUntilFilterMax { get; set; }

        protected IActorRelationsAppService _actorRelationsAppService;

        public IndexModelBase(IActorRelationsAppService actorRelationsAppService)
        {
            _actorRelationsAppService = actorRelationsAppService;
        }

        public virtual async Task OnGetAsync()
        {

            await Task.CompletedTask;
        }
    }
}