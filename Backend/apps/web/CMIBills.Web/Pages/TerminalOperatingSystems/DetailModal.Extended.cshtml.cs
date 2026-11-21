using CMIBills.MerchantConfiguration.Operators;
using CMIBills.MerchantConfiguration.TerminalBrands;
using CMIBills.MerchantConfiguration.TerminalModels;
using CMIBills.MerchantConfiguration.TerminalOperatingSystems;

namespace CMIBills.MerchantConfiguration.Web.Pages.TerminalOperatingSystems
{
    public class DetailModalModel : DetailModalModelBase
    {
        public DetailModalModel(ITerminalOperatingSystemsAppService terminalOpSysAppService)
            : base(terminalOpSysAppService)
        {
        }
    }
}
