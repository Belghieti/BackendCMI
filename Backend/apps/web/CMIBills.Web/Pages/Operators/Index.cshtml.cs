using CMIBills.MerchantConfiguration.Actors;
using CMIBills.MerchantConfiguration.Operators;
using CMIBills.MerchantConfiguration.OperatorTypes;
using CMIBills.MerchantConfiguration.Shared;
using CMIBills.MerchantConfiguration.TerminalBrands;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.AspNetCore.Mvc.UI.Bootstrap.TagHelpers.Form;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;

namespace CMIBills.MerchantConfiguration.Web.Pages.Operators
{
    public abstract class IndexModelBase : AbpPageModel
    {
        public Dictionary<Guid, string> ActorDictionary { get; set; } = new();
        public Dictionary<Guid, string> OperatorTypeDictionary { get; set; } = new();
        public List<SelectListItem> ActorSelectList { get; set; } = new();
        public List<SelectListItem> OperatorTypeSelectList { get; set; } = new();
        public List<SelectListItem> ParentSelectList { get; set; } = new();
        public string? ActorIdFilter { get; set; }
        public string? ContactEmailFilter { get; set; }
        public string? ContactPhoneFilter { get; set; }
        public string? OperatorTypeIdFilter { get; set; }
        public string? GovernmentLicenseFilter { get; set; }
        public string? RegulatoryBodyFilter { get; set; }
        public string? OperatingLicenseFilter { get; set; }
        public DateTime? LicenseExpiryDateFilterMin { get; set; }

        public DateTime? LicenseExpiryDateFilterMax { get; set; }
        public string? CompanySizeFilter { get; set; }
        public string? IndustryFilter { get; set; }
        public string? WebsiteFilter { get; set; }
        public int? EmployeeCountFilterMin { get; set; }

        public int? EmployeeCountFilterMax { get; set; }
        public string? ParentCompanyIdFilter { get; set; }

        protected IActorsAppService _actorsAppService;
        protected IOperatorTypesAppService _operatorTypesAppService;

        public IndexModelBase(IActorsAppService actorsAppService,
            IOperatorTypesAppService operatorTypesAppService)
        {
            _actorsAppService = actorsAppService;
            _operatorTypesAppService = operatorTypesAppService;
        }

        public virtual async Task OnGetAsync()
        {
            var actors = await _actorsAppService.GetListAsync(new GetActorsInput());
            ActorDictionary = actors.Items.ToDictionary(x => x.Id, x => x.Name);
            
            // Créer les listes de sélection pour les filtres
            ActorSelectList = new List<SelectListItem>
            {
                new SelectListItem("Tous les acteurs", "", string.IsNullOrEmpty(ActorIdFilter))
            };
            ActorSelectList.AddRange(actors.Items.Select(x => new SelectListItem(x.Name, x.Id.ToString(), ActorIdFilter == x.Id.ToString())));

            var operatorTypes = await _operatorTypesAppService.GetListAsync(new GetOperatorTypesInput());
            OperatorTypeDictionary = operatorTypes.Items.ToDictionary(x => x.Id, x => x.Label);
            
            OperatorTypeSelectList = new List<SelectListItem>
            {
                new SelectListItem("Tous les types", "", string.IsNullOrEmpty(OperatorTypeIdFilter))
            };
            OperatorTypeSelectList.AddRange(operatorTypes.Items.Select(x => new SelectListItem(x.Label, x.Id.ToString(), OperatorTypeIdFilter == x.Id.ToString())));

            // Pour les parents, on utilise la même liste que les acteurs
            ParentSelectList = new List<SelectListItem>
            {
                new SelectListItem("Tous les parents", "", string.IsNullOrEmpty(ParentCompanyIdFilter))
            };
            ParentSelectList.AddRange(actors.Items.Select(x => new SelectListItem(x.Name, x.Id.ToString(), ParentCompanyIdFilter == x.Id.ToString())));
        }

    }
}