using CMIBills.MerchantConfiguration.Actors;
using CMIBills.MerchantConfiguration.PdvTypes;
using CMIBills.MerchantConfiguration.PointsOfServices;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;

namespace CMIBills.MerchantConfiguration.Web.Pages.PointsOfServices
{
    public class DetailModalModelBase : AbpPageModel
    {
        [HiddenInput]
        [BindProperty(SupportsGet = true)]
        public Guid Id { get; set; }

        public string ActorName { get; set; }
        public string PdvTypes { get; set; }

        protected IPointsOfServicesAppService _pointsOfServicesAppService;
        protected IActorsAppService _actorsAppService;
        protected IPdvTypesAppService _pdvTypesAppService;

        public PointsOfServiceDto PointsOfService { get; set; }

        public DetailModalModelBase(IPointsOfServicesAppService pointsOfServicesAppService,
            IActorsAppService actorsAppService,
            IPdvTypesAppService pdvTypesAppService)
        {
            _pointsOfServicesAppService = pointsOfServicesAppService;
            _actorsAppService = actorsAppService;
            _pdvTypesAppService = pdvTypesAppService;
        }

        public async Task OnGetAsync(Guid id)
        {
            PointsOfService = await _pointsOfServicesAppService.GetAsync(id);

            var GetActor = await _actorsAppService.GetListAsync(new GetActorsInput());
            ActorName = GetActor.Items
                .FirstOrDefault(t => t.Id == PointsOfService.ActorId)?.Name ?? "N/A";

            var PdvsType = await _pdvTypesAppService.GetListAsync(new GetPdvTypesInput());
            PdvTypes = PdvsType.Items
                .FirstOrDefault(t => t.Id == PointsOfService.PdvTypeId)?.Label ?? "N/A";
        }
    }
}
