using CMIBills.MerchantConfiguration.Actors;
using CMIBills.MerchantConfiguration.PointsOfServices;
using CMIBills.MerchantConfiguration.TerminalBrands;
using CMIBills.MerchantConfiguration.TerminalCapacities;
using CMIBills.MerchantConfiguration.TerminalModels;
using CMIBills.MerchantConfiguration.TerminalOperatingSystems;
using CMIBills.MerchantConfiguration.TerminalStatuses;
using CMIBills.MerchantConfiguration.TerminalTypes;
using CMIBills.POSAuthentication.Terminals;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using YamlDotNet.Core;

namespace CMIBills.POSAuthentication.Web.Pages.Terminals
{
    public class DetailModalModelBase : AbpPageModel
    {
        [HiddenInput]
        [BindProperty(SupportsGet = true)]
        public Guid Id { get; set; }

        [BindProperty]
        public TerminalDto Terminal { get; set; }
        public string ActorName { get; set; }
        public string PdvName { get; set; }
        public string TerminalBarand { get; set; }
        public string TerminalModel { get; set; }
        public string TerminalOPSys { get; set; }
        public string Terminalstatus { get; set; }
        public string Terminalcapacities { get; set; }
        public string Terminaltype { get; set; }

        protected ITerminalsAppService _terminalsAppService;
        protected IActorsAppService _actorsAppService;
        protected IPointsOfServicesAppService _pdvAppService;
        protected ITerminalBrandsAppService _terminalBrandsAppService;
        protected ITerminalModelsAppService _terminalModelsAppService;
        protected ITerminalOperatingSystemsAppService _terminalOpSysAppService;
        protected ITerminalStatusesAppService _terminalStatusAppService;
        protected ITerminalTypesAppService _terminalTypesAppService;
        protected ITerminalCapacitiesAppService _terminalCapacitiesAppService;

        public DetailModalModelBase(ITerminalsAppService terminalsAppService,
             IActorsAppService actorsAppService,
             IPointsOfServicesAppService pdvAppService,
             ITerminalBrandsAppService terminalBrandsAppService,
             ITerminalModelsAppService terminalModelsAppService,
             ITerminalOperatingSystemsAppService terminalOpeSysAppService,
             ITerminalStatusesAppService terminalStatusAppService,
             ITerminalTypesAppService terminalTypesAppService,
             ITerminalCapacitiesAppService terminalCapacitiesAppService
             )
        {
            _terminalsAppService = terminalsAppService;
            _actorsAppService = actorsAppService;
            _pdvAppService = pdvAppService;
            _terminalBrandsAppService = terminalBrandsAppService;
            _terminalModelsAppService = terminalModelsAppService;
            _terminalOpSysAppService = terminalOpeSysAppService;
            _terminalStatusAppService = terminalStatusAppService;
            _terminalCapacitiesAppService = terminalCapacitiesAppService;
            _terminalTypesAppService = terminalTypesAppService;

        }

        public virtual async Task OnGetAsync()
        {
            var terminal = await _terminalsAppService.GetAsync(Id);

            var GetActor = await _actorsAppService.GetListAsync(new GetActorsInput());
            ActorName = GetActor.Items
                .FirstOrDefault(t => t.Id == terminal.ActorId)?.Name ?? "N/A";

            var Getterminalbrand = await _terminalBrandsAppService.GetListAsync(new GetTerminalBrandsInput());
            TerminalBarand = Getterminalbrand.Items
                .FirstOrDefault(t => t.Id == terminal.ActorId)?.Name ?? "N/A";

            var Getterminalmodel = await _terminalModelsAppService.GetListAsync(new GetTerminalModelsInput());
            TerminalModel = Getterminalmodel.Items
                .FirstOrDefault(t => t.Id == terminal.ActorId)?.ModelName ?? "N/A";


            var Getterminalopsys = await _terminalOpSysAppService.GetListAsync(new GetTerminalOperatingSystemsInput()); 
            TerminalOPSys = Getterminalopsys.Items
                .FirstOrDefault(t => t.Id == terminal.TerminalOsId)?.Name ?? "N/A";

            var Getterminalstatus = await _terminalStatusAppService.GetListAsync(new GetTerminalStatusesInput());
            Terminalstatus = Getterminalstatus.Items
                .FirstOrDefault(t => t.Id == terminal.TerminalStatusId)?.Label ?? "N/A";

            var Getterminalcapacities = await _terminalCapacitiesAppService.GetListAsync(new GetTerminalCapacitiesInput());
            Terminalcapacities = Getterminalcapacities.Items
                .FirstOrDefault(t => t.Id == terminal.TerminalCapacityId)?.Name ?? "N/A";

            var Getterminaltypes = await _terminalTypesAppService.GetListAsync(new GetTerminalTypesInput());
            Terminaltype = Getterminaltypes.Items
                .FirstOrDefault(t => t.Id == terminal.TerminalTypeId)?.Name ?? "N/A";


        }
    }
}
