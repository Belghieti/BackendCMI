using CMIBills.MerchantConfiguration.Operators;
using CMIBills.MerchantConfiguration.TerminalBrands;
using CMIBills.MerchantConfiguration.TerminalModels;

namespace CMIBills.MerchantConfiguration.Web.Pages.TerminalModels
{
    public class DetailModalModel : DetailModalModelBase
    {
        public DetailModalModel(ITerminalModelsAppService terminalModelsAppService,
            ITerminalBrandsAppService terminalBrandsAppService)
            : base(terminalModelsAppService, terminalBrandsAppService)
        {
        }
    }
}
