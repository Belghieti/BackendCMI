using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using Volo.Abp.AspNetCore.Mvc.UI.Bootstrap.TagHelpers.Form;
using CMIBills.Creances.Bills;
using CMIBills.Creances.Shared;

namespace CMIBills.Creances.Web.Pages.Bills
{
    public abstract class IndexModelBase : AbpPageModel
    {
        public string? BillerIdFilter { get; set; }
        public string? ReferenceFilter { get; set; }
        public string? ExternalReferenceFilter { get; set; }
        public string? NameFilter { get; set; }
        public string? DescriptionFilter { get; set; }
        public string? CategoryFilter { get; set; }
        public string? CurrencyFilter { get; set; }
        public string? PriorityFilter { get; set; }
        public string? StatusFilter { get; set; }
        public string? FtouratiIdFilter { get; set; }
        public DateTime? SyncDateFilterMin { get; set; }

        public DateTime? SyncDateFilterMax { get; set; }
        [SelectItems(nameof(IsActiveBoolFilterItems))]
        public string IsActiveFilter { get; set; }

        public List<SelectListItem> IsActiveBoolFilterItems { get; set; } =
            new List<SelectListItem>
            {
                new SelectListItem("", ""),
                new SelectListItem("Yes", "true"),
                new SelectListItem("No", "false"),
            };
        public string? NotesFilter { get; set; }

        protected IBillsAppService _billsAppService;

        public IndexModelBase(IBillsAppService billsAppService)
        {
            _billsAppService = billsAppService;
        }

        public virtual async Task OnGetAsync()
        {

            await Task.CompletedTask;
        }
    }
}