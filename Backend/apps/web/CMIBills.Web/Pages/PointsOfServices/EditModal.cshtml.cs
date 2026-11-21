using CMIBills.MerchantConfiguration.Actors;
using CMIBills.MerchantConfiguration.OperatorTypes;
using CMIBills.MerchantConfiguration.PdvTypes;
using CMIBills.MerchantConfiguration.PointsOfServices;
using CMIBills.MerchantConfiguration.Services.Dtos.Operators;
using CMIBills.MerchantConfiguration.Services.Dtos.PointsOfServices;
using CMIBills.MerchantConfiguration.Shared;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using static CMIBills.MerchantConfiguration.Permissions.MerchantConfigurationPermissions;
using CMIBills.Payment.PaymentMethods;

namespace CMIBills.MerchantConfiguration.Web.Pages.PointsOfServices
{
    public abstract class EditModalModelBase : AbpPageModel
    {
        [HiddenInput]
        [BindProperty(SupportsGet = true)]
        public Guid Id { get; set; }

        [BindProperty]
        public PointsOfServiceUpdateViewModel PointsOfService { get; set; }
        public List<SelectListItem> Actor { get; set; }
        public List<SelectListItem> PdvTypes { get; set; }
        public List<SelectListItem> Parents { get; set; }
        public List<SelectListItem> PaymentMethods { get; set; }

        protected IPointsOfServicesAppService _pointsOfServicesAppService;
        protected IActorsAppService _actorsAppService;
        protected IPdvTypesAppService _pdvTypesAppService;
        protected IPaymentMethodsAppService _paymentMethodsAppService;
        
        public EditModalModelBase(IPointsOfServicesAppService pointsOfServicesAppService,
           IActorsAppService actorsAppService,
           IPdvTypesAppService pdvTypesAppService,
           IPaymentMethodsAppService paymentMethodsAppService)
        {
            _pointsOfServicesAppService = pointsOfServicesAppService;
            _actorsAppService = actorsAppService;
            _pdvTypesAppService = pdvTypesAppService;
            _paymentMethodsAppService = paymentMethodsAppService;

            PointsOfService = new();
            Actor = new();
            PdvTypes = new();
            Parents = new();
            PaymentMethods = new();
        }

        public virtual async Task OnGetAsync()
        {
            var pointsOfService = await _pointsOfServicesAppService.GetWithActorAsync(Id);
            PointsOfService = ObjectMapper.Map<PointsOfServiceWithActorDto, PointsOfServiceUpdateViewModel>(pointsOfService);

            // Remplir la liste d�roulante Actors
            var actor = await _actorsAppService.GetListAsync(new GetActorsInput());
            
            Parents = actor.Items
                .Select(t => new SelectListItem(t.Name, t.Id.ToString(), t.Id == PointsOfService.ParentActorId))
                .ToList();

            // Remplir la liste d�roulante PdvTypes
            var types = await _pdvTypesAppService.GetListAsync(new GetPdvTypesInput());
            PdvTypes = types.Items
                .Select(t => new SelectListItem(t.Label, t.Id.ToString(), t.Id == PointsOfService.PdvTypeId))
                .ToList();

            // Load payment methods for Tab 2
            var pms = await _paymentMethodsAppService.GetListAsync(new GetPaymentMethodsInput { MaxResultCount = LimitedResultRequestDto.MaxMaxResultCount });
            PaymentMethods = BuildSelectList(
                pms.Items,
                t => t.Name,
                t => t.Id.ToString()
            );
        }

        public virtual async Task<IActionResult> OnPostAsync()
        {
            try
            {
                Logger.LogInformation("[PointsOfServiceEdit] OnPostAsync called");
                Logger.LogInformation("[PointsOfServiceEdit] Is AJAX request: {IsAjax}", Request.Headers["X-Requested-With"] == "XMLHttpRequest");
                
                await _pointsOfServicesAppService.UpdateWithActorAsync(Id, ObjectMapper.Map<PointsOfServiceUpdateViewModel, PointsOfServiceWithActorUpdateDto>(PointsOfService));
                
                Logger.LogInformation("[PointsOfServiceEdit] Successfully updated PointsOfService");
                
                // Return JSON response for AJAX requests
                if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                {
                    Logger.LogInformation("[PointsOfServiceEdit] Returning JSON response for AJAX");
                    return new JsonResult(new { success = true, message = "Point de service mis à jour avec succès" });
                }
                
                Logger.LogInformation("[PointsOfServiceEdit] Returning NoContent for normal request");
                return NoContent();
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "[PointsOfServiceEdit] Error updating PointsOfService");
                
                if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                {
                    Logger.LogInformation("[PointsOfServiceEdit] Returning JSON error response for AJAX");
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

    public class PointsOfServiceUpdateViewModel : PointsOfServiceWithActorUpdateDto
    {
    }
}