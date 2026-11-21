using CMIBills.MerchantConfiguration.Actors;
using CMIBills.MerchantConfiguration.Operators;
using CMIBills.MerchantConfiguration.OperatorTypes;
using CMIBills.MerchantConfiguration.Services.Dtos.Operators;
using CMIBills.MerchantConfiguration.TerminalBrands;
using Microsoft.AspNetCore.Mvc;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using static CMIBills.MerchantConfiguration.Permissions.MerchantConfigurationPermissions;

namespace CMIBills.MerchantConfiguration.Web.Pages.Operators
{
    public class DetailModalModelBase : AbpPageModel
    {
        [HiddenInput]
        [BindProperty(SupportsGet = true)]
        public Guid Id { get; set; }

        public string ActorName { get; set; }
        public string OperatorTypeName { get; set; }
        public string ParentName { get; set; }

        private readonly IOperatorsAppService _operatorsAppService;
        private readonly IOperatorTypesAppService _operatorTypesAppService;
        private readonly IActorsAppService _actorsAppService;

        public OperatorWithActorDto Operator { get; set; }

        public DetailModalModelBase(IOperatorsAppService operatorsAppService,
            IOperatorTypesAppService operatorTypesAppService,
            IActorsAppService actorsAppService)
        {
            _operatorsAppService = operatorsAppService;
            _operatorTypesAppService = operatorTypesAppService;
            _actorsAppService = actorsAppService;
        }

        public async Task OnGetAsync(Guid id)
        {
            Operator = await _operatorsAppService.GetWithActorAsync(id);
            
            // Avec GetWithActorAsync, les informations d'acteur sont déjà incluses
            ActorName = Operator.Actor?.Name ?? "N/A";
            OperatorTypeName = Operator.OperatorTypeId != Guid.Empty ? 
                (await _operatorTypesAppService.GetListAsync(new GetOperatorTypesInput()))
                    .Items.FirstOrDefault(t => t.Id == Operator.OperatorTypeId)?.Label ?? "N/A" 
                : "N/A";
            ParentName = Operator.ParentCompanyId != Guid.Empty ? 
                (await _actorsAppService.GetListAsync(new GetActorsInput()))
                    .Items.FirstOrDefault(t => t.Id == Operator.ParentCompanyId)?.Name ?? "N/A" 
                : "N/A";
        }
    }
}
