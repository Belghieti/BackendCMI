using CMIBills.MerchantConfiguration.Operators;
using CMIBills.MerchantConfiguration.TerminalBrands;

namespace CMIBills.MerchantConfiguration.Web.Pages.TerminalBrands
{
    public class DetailModalModel : DetailModalModelBase
    {
        public DetailModalModel(ITerminalBrandsAppService terminalBrandsAppService)
            : base(terminalBrandsAppService)
        {
        }
    }
}
