using CMIBills.MerchantConfiguration.Actors;
using CMIBills.MerchantConfiguration.Billers;
using CMIBills.MerchantConfiguration.Shared;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.AspNetCore.Mvc.UI.Bootstrap.TagHelpers.Form;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;

namespace CMIBills.MerchantConfiguration.Web.Pages.Billers
{
    public abstract class IndexModelBase : AbpPageModel
    {
        public Dictionary<Guid, string> ActorDictionary { get; set; } = new();
        public string? ActorIdFilter { get; set; }
        public string? BusinessTypeFilter { get; set; }
        public string? VatNumberFilter { get; set; }
        public string? BankAccountNumberFilter { get; set; }
        public string? BankNameFilter { get; set; }
        public string? IbanFilter { get; set; }
        public string? SwiftFilter { get; set; }
        public decimal? CreditLimitFilterMin { get; set; }

        public decimal? CreditLimitFilterMax { get; set; }
        public int? PaymentTermsFilterMin { get; set; }

        public int? PaymentTermsFilterMax { get; set; }
        public DateTime? ContractStartDateFilterMin { get; set; }

        public DateTime? ContractStartDateFilterMax { get; set; }
        public DateTime? ContractEndDateFilterMin { get; set; }

        public DateTime? ContractEndDateFilterMax { get; set; }
        public decimal? CommissionRateFilterMin { get; set; }

        public decimal? CommissionRateFilterMax { get; set; }
        public string? RiskLevelFilter { get; set; }
        public string? KycStatusFilter { get; set; }
        public string? FatouratiIdFilter { get; set; }
        public string? ParentActorIdFilter { get; set; }

        protected IBillersAppService _billersAppService;
        protected IActorsAppService _actorsAppService;

        public IndexModelBase(IBillersAppService billersAppService,
            IActorsAppService actorsAppService)
        {
            _billersAppService = billersAppService;
            _actorsAppService = actorsAppService;
        }

        public virtual async Task OnGetAsync()
        {
            var actors = await _actorsAppService.GetListAsync(new GetActorsInput());
            ActorDictionary = actors.Items.ToDictionary(x => x.Id, x => x.Name);
        }
    }
}