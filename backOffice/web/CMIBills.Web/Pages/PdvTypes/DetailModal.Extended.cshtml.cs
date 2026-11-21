using CMIBills.MerchantConfiguration.PdvTypes;
using CMIBills.MerchantConfiguration.Web.Pages.PdvTypes;

namespace CMIBills.MerchantConfiguration.Web.Pages.PdvTypes
{
    public class DetailModalModel : DetailModalModelBase
    {
        public DetailModalModel(IPdvTypesAppService pdvTypesAppService)
            : base(pdvTypesAppService)
        {
        }
    }
}
