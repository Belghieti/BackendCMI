using CMIBills.MerchantConfiguration.Operators;
using CMIBills.MerchantConfiguration.TerminalTypes;

namespace CMIBills.MerchantConfiguration.Web.Pages.TerminalTypes
{
    public class DetailModalModel : DetailModalModelBase
    {
        public DetailModalModel(ITerminalTypesAppService terminalTypesAppService)
            : base(terminalTypesAppService)
        {
        }
    }
}
