using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using Volo.Abp.AspNetCore.Mvc.UI.Bootstrap.TagHelpers.Form;
using CMIBills.Payment.PaymentMethods;
using CMIBills.Payment.Shared;

namespace CMIBills.Payment.Web.Pages.PaymentMethods
{
    public abstract class IndexModelBase : AbpPageModel
    {
        public string? NameFilter { get; set; }
        public string? CodeFilter { get; set; }
        public string? DescriptionFilter { get; set; }
        public string? ProviderFilter { get; set; }
        [SelectItems(nameof(IsActiveBoolFilterItems))]
        public string IsActiveFilter { get; set; }

        public List<SelectListItem> IsActiveBoolFilterItems { get; set; } =
            new List<SelectListItem>
            {
                new SelectListItem("", ""),
                new SelectListItem("Yes", "true"),
                new SelectListItem("No", "false"),
            };
        public decimal? MinAmountFilterMin { get; set; }

        public decimal? MinAmountFilterMax { get; set; }
        public decimal? MaxAmountFilterMin { get; set; }

        public decimal? MaxAmountFilterMax { get; set; }
        public decimal? TransactionFeeFilterMin { get; set; }

        public decimal? TransactionFeeFilterMax { get; set; }
        public string? SupportedCurrenciesFilter { get; set; }
        public string? RequiredFieldsFilter { get; set; }
        public string? ConfigurationFilter { get; set; }
        public string? ApiEndpointFilter { get; set; }
        [SelectItems(nameof(TestModeBoolFilterItems))]
        public string TestModeFilter { get; set; }

        public List<SelectListItem> TestModeBoolFilterItems { get; set; } =
            new List<SelectListItem>
            {
                new SelectListItem("", ""),
                new SelectListItem("Yes", "true"),
                new SelectListItem("No", "false"),
            };
        public int? PriorityFilterMin { get; set; }

        public int? PriorityFilterMax { get; set; }
        public string? IconUrlFilter { get; set; }

        protected IPaymentMethodsAppService _paymentMethodsAppService;

        public IndexModelBase(IPaymentMethodsAppService paymentMethodsAppService)
        {
            _paymentMethodsAppService = paymentMethodsAppService;
        }

        public virtual async Task OnGetAsync()
        {

            await Task.CompletedTask;
        }
    }
}