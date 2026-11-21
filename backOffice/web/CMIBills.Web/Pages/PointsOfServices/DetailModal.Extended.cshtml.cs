using CMIBills.MerchantConfiguration.Actors;
using CMIBills.MerchantConfiguration.Operators;
using CMIBills.MerchantConfiguration.PdvTypes;
using CMIBills.MerchantConfiguration.PointsOfServices;
using CMIBills.MerchantConfiguration.Web.Pages.PointsOfServices;

namespace CMIBills.MerchantConfiguration.Web.Pages.PointsOfServices
{
    public class DetailModalModel : DetailModalModelBase
    {
        public DetailModalModel(IPointsOfServicesAppService pointsOfServicesAppService,
            IActorsAppService actorsAppService,
            IPdvTypesAppService pdvTypesAppService)
            : base(pointsOfServicesAppService, actorsAppService, pdvTypesAppService)
        {
        }
    }
}
