using CMIBills.MerchantConfiguration.Actors;
using CMIBills.MerchantConfiguration.OperatorTypes;
using CMIBills.MerchantConfiguration.PdvTypes;
using CMIBills.MerchantConfiguration.PointsOfServices;
using CMIBills.MerchantConfiguration.Shared;
using CMIBills.MerchantConfiguration.Services.Dtos.PointsOfServices;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.Payment.PaymentMethods;

namespace CMIBills.MerchantConfiguration.Web.Pages.PointsOfServices
{
    public abstract class CreateModalModelBase : AbpPageModel
    {

        [BindProperty]
        public PointsOfServiceCreateViewModel PointsOfService { get; set; }
        public List<SelectListItem> Actor { get; set; }
        public List<SelectListItem> PdvTypes { get; set; }
        public List<SelectListItem> PaymentMethods { get; set; }

        protected IPointsOfServicesAppService _pointsOfServicesAppService;
        protected IActorsAppService _actorsAppService;
        protected IPdvTypesAppService _pdvTypesAppService;
        protected IPaymentMethodsAppService _paymentMethodsAppService;

        public CreateModalModelBase(IPointsOfServicesAppService pointsOfServicesAppService,
            IActorsAppService actorsAppService,
            IPdvTypesAppService pdvTypesAppService,
            IPaymentMethodsAppService paymentMethodsAppService)
        {
            _pointsOfServicesAppService = pointsOfServicesAppService;
            _actorsAppService = actorsAppService;
            _pdvTypesAppService = pdvTypesAppService;

            PointsOfService = new();
            Actor = new();
            PdvTypes = new();
            PaymentMethods = new();
            _paymentMethodsAppService = paymentMethodsAppService;
        }

        public virtual async Task OnGetAsync()
        {
            PointsOfService = new PointsOfServiceCreateViewModel();

            Actor = BuildSelectList(
                (await _actorsAppService.GetListAsync(new GetActorsInput())).Items,
                t => t.Name,
                t => t.Id.ToString()
            );

            PdvTypes = BuildSelectList(
                (await _pdvTypesAppService.GetListAsync(new GetPdvTypesInput())).Items,
                t => t.Label,
                t => t.Id.ToString()
            );

            // Load payment methods for Tab 2
            var pms = await _paymentMethodsAppService.GetListAsync(new GetPaymentMethodsInput { MaxResultCount = LimitedResultRequestDto.MaxMaxResultCount });
            PaymentMethods = BuildSelectList(
                pms.Items,
                t => t.Name,
                t => t.Id.ToString()
            );
        }

        // Used by JS: /PointsOfServices/CreateModal?handler=PdvTypesByActor&actorId=...
        public virtual async Task<JsonResult> OnGetPdvTypesByActorAsync(Guid actorId)
        {
            var list = await _pdvTypesAppService.GetListAsync(new GetPdvTypesInput());
            var result = list.Items.Select(x => new
            {
                id = x.Id,
                name = string.IsNullOrWhiteSpace(x.Label) ? x.Id.ToString() : x.Label
            }).ToList();

            return new JsonResult(result);
        }

        public virtual async Task<IActionResult> OnPostAsync()
        {
            try
            {
                Logger.LogInformation("[PointsOfService] OnPostAsync called");
                Logger.LogInformation("[PointsOfService] Is AJAX request: {IsAjax}", Request.Headers["X-Requested-With"] == "XMLHttpRequest");
                Logger.LogInformation("[PointsOfService] Content-Type: {ContentType}", Request.ContentType);
                
                await _pointsOfServicesAppService.CreateWithActorAsync(ObjectMapper.Map<PointsOfServiceCreateViewModel, PointsOfServiceWithActorCreateDto>(PointsOfService));
                
                Logger.LogInformation("[PointsOfService] Successfully created PointsOfService");
                
                // Return JSON response for AJAX requests
                if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                {
                    Logger.LogInformation("[PointsOfService] Returning JSON response for AJAX");
                    return new JsonResult(new { success = true, message = "Point de service créé avec succès" });
                }
                
                Logger.LogInformation("[PointsOfService] Returning NoContent for normal request");
                return NoContent();
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "[PointsOfService] Error creating PointsOfService");
                
                if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                {
                    Logger.LogInformation("[PointsOfService] Returning JSON error response for AJAX");
                    return new JsonResult(new { success = false, message = ex.Message });
                }
                
                throw;
            }
        }

        protected List<SelectListItem> BuildSelectList<T>(IEnumerable<T> items, Func<T, string> textSelector, Func<T, string> valueSelector)
        {
            var list = new List<SelectListItem>
            {
                new SelectListItem { Text = "Choisir...", Value = "", Selected = true }
            };
            list.AddRange(items.Select(item => new SelectListItem
            {
                Text = textSelector(item),
                Value = valueSelector(item)
            }));
            return list;
        }
    }


    public class PointsOfServiceCreateViewModel : PointsOfServiceWithActorCreateDto
    {
    }
}