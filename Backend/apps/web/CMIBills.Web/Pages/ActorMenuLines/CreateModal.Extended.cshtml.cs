using CMIBills.MerchantConfiguration.ActorMenuLines;

namespace CMIBills.MerchantConfiguration.Web.Pages.ActorMenuLines
{
    public class CreateModalModel : CreateModalModelBase
    {
        public CreateModalModel(IActorMenuLinesAppService actorMenuLinesAppService)
            : base(actorMenuLinesAppService)
        {
        }
    }
}
