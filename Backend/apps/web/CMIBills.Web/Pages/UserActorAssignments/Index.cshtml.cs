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
using CMIBills.MerchantConfiguration.UserActorAssignments;
using CMIBills.MerchantConfiguration.Shared;

namespace CMIBills.MerchantConfiguration.Web.Pages.UserActorAssignments
{
    public abstract class IndexModelBase : AbpPageModel
    {
        public string? UserIdFilter { get; set; }
        public string? ActorIdFilter { get; set; }
        public ActorType? AssignedActorTypeFilter { get; set; }
        [SelectItems(nameof(IsActiveBoolFilterItems))]
        public string IsActiveFilter { get; set; }

        public List<SelectListItem> IsActiveBoolFilterItems { get; set; } =
            new List<SelectListItem>
            {
                new SelectListItem("", ""),
                new SelectListItem("Yes", "true"),
                new SelectListItem("No", "false"),
            };
        public string? AssignedByFilter { get; set; }
        public DateTime? ExpiresAtFilterMin { get; set; }

        public DateTime? ExpiresAtFilterMax { get; set; }
        public string? ReasonFilter { get; set; }

        protected IUserActorAssignmentsAppService _userActorAssignmentsAppService;

        public IndexModelBase(IUserActorAssignmentsAppService userActorAssignmentsAppService)
        {
            _userActorAssignmentsAppService = userActorAssignmentsAppService;
        }

        public virtual async Task OnGetAsync()
        {

            await Task.CompletedTask;
        }
    }
}