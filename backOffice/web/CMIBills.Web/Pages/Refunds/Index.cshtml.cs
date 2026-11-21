using CMIBills.Payment.Enums.Payments;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using Volo.Abp.AspNetCore.Mvc.UI.Bootstrap.TagHelpers.Form;
using CMIBills.Payment.Refunds;
using CMIBills.Payment.Shared;

namespace CMIBills.Payment.Web.Pages.Refunds
{
    public abstract class IndexModelBase : AbpPageModel
    {
        public string? RefundReferenceFilter { get; set; }
        public string? FatouratiTransactionRefFilter { get; set; }
        public string? PaymentRefFilter { get; set; }
        public string? PaymentSystemTransactionRefFilter { get; set; }
        public string? OrderIdFilter { get; set; }
        public string? ChannelCodeFilter { get; set; }
        public string? OperatorCodeFilter { get; set; }
        public string? SourceIdFilter { get; set; }
        public string? TokenRefFilter { get; set; }
        public decimal? RefundedAmountFilterMin { get; set; }

        public decimal? RefundedAmountFilterMax { get; set; }
        public string? CurrencyFilter { get; set; }
        public RefundStatus? StatusFilter { get; set; }
        public DateTime? TransactionDateFilterMin { get; set; }

        public DateTime? TransactionDateFilterMax { get; set; }
        [SelectItems(nameof(IsIntegrityVerifiedBoolFilterItems))]
        public string IsIntegrityVerifiedFilter { get; set; }

        public List<SelectListItem> IsIntegrityVerifiedBoolFilterItems { get; set; } =
            new List<SelectListItem>
            {
                new SelectListItem("", ""),
                new SelectListItem("Yes", "true"),
                new SelectListItem("No", "false"),
            };
        public string? RefundSplitFilter { get; set; }
        public string? MetadataFilter { get; set; }

        protected IRefundsAppService _refundsAppService;

        public IndexModelBase(IRefundsAppService refundsAppService)
        {
            _refundsAppService = refundsAppService;
        }

        public virtual async Task OnGetAsync()
        {

            await Task.CompletedTask;
        }
    }
}