using CMIBills.MerchantConfiguration.TerminalCapacities;

namespace CMIBills.MerchantConfiguration.Web.Pages.TerminalCapacities
{
    public class DetailModalModel : DetailModalModelBase
    {
        public DetailModalModel(ITerminalCapacitiesAppService terminalCapacitiesAppService)
            :base(terminalCapacitiesAppService)
        {
        }
    }
}
