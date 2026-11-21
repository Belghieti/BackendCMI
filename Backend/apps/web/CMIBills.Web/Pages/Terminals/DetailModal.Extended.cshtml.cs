using CMIBills.MerchantConfiguration.Actors;
using CMIBills.MerchantConfiguration.PointsOfServices;
using CMIBills.MerchantConfiguration.TerminalBrands;
using CMIBills.MerchantConfiguration.TerminalCapacities;
using CMIBills.MerchantConfiguration.TerminalModels;
using CMIBills.MerchantConfiguration.TerminalOperatingSystems;
using CMIBills.MerchantConfiguration.TerminalStatuses;
using CMIBills.MerchantConfiguration.TerminalTypes;
using CMIBills.POSAuthentication.Terminals;

namespace CMIBills.POSAuthentication.Web.Pages.Terminals
{
    public class DetailModalModel : DetailModalModelBase
    {
        public DetailModalModel(ITerminalsAppService terminalsAppService,
             IActorsAppService actorsAppService,
             IPointsOfServicesAppService pdvAppService,
             ITerminalBrandsAppService terminalBrandsAppService,
             ITerminalModelsAppService terminalModelsAppService,
             ITerminalOperatingSystemsAppService terminalOpeSysAppService,
             ITerminalStatusesAppService terminalStatusAppService,
             ITerminalTypesAppService terminalTypesAppService,
             ITerminalCapacitiesAppService terminalCapacitiesAppService
             )
             : base(terminalsAppService, actorsAppService, pdvAppService, terminalBrandsAppService, terminalModelsAppService, terminalOpeSysAppService, terminalStatusAppService, terminalTypesAppService, terminalCapacitiesAppService)
        {
        }
    }
}
