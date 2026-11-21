using CMIBills.MerchantConfiguration.Actors;
using CMIBills.MerchantConfiguration.Billers;
using CMIBills.MerchantConfiguration.Operators;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using static CMIBills.MerchantConfiguration.Permissions.MerchantConfigurationPermissions;

namespace CMIBills.MerchantConfiguration.Web.Pages.Billers
{
    public class DetailModalModelBase : PageModel
    {
        [HiddenInput]
        [BindProperty(SupportsGet = true)]
        public Guid Id { get; set; }

        public string ActorName { get; set; }
        private readonly IBillersAppService _billersAppService;
        private readonly IActorsAppService _actorsAppService;

        public BillerDto biller { get; set; }

        public DetailModalModelBase(IBillersAppService billersAppService,
            IActorsAppService actorsAppService)
        {
            _billersAppService = billersAppService;
            _actorsAppService = actorsAppService;
        }

        public async Task OnGetAsync(Guid id)
        {
            biller = await _billersAppService.GetAsync(id);
            var GetActor = await _actorsAppService.GetListAsync(new GetActorsInput());

            ActorName = GetActor.Items
                .FirstOrDefault(t => t.Id == biller.ActorId)?.Name ?? "N/A";
        }
    }
}
