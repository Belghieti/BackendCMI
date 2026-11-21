using CMIBills.MerchantConfiguration.TerminalStatuses;

namespace CMIBills.MerchantConfiguration.Web.Pages.TerminalStatuses
{
    public class DetailModalModel : DetailModalModelBase
    {
        public DetailModalModel(ITerminalStatusesAppService terminalStatusesAppService)
            : base(terminalStatusesAppService)
        {
        }
    }
}
