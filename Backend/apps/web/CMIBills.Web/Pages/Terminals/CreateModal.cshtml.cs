using CMIBills.Creances.Bills;
using CMIBills.MerchantConfiguration.Actors;
using CMIBills.MerchantConfiguration.BillGroups;
using CMIBills.MerchantConfiguration.PdvTypes;
using CMIBills.MerchantConfiguration.PointsOfServices;
using CMIBills.MerchantConfiguration.Services.Dtos.PointsOfServices;
using CMIBills.MerchantConfiguration.TerminalBrands;
using CMIBills.MerchantConfiguration.TerminalCapacities;
using CMIBills.MerchantConfiguration.TerminalModels;
using CMIBills.MerchantConfiguration.TerminalOperatingSystems;
using CMIBills.MerchantConfiguration.TerminalStatuses;
using CMIBills.MerchantConfiguration.TerminalTypes;
using CMIBills.POSAuthentication.Services.Dtos.Terminals;
using CMIBills.POSAuthentication.Shared;
using CMIBills.POSAuthentication.Terminals;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using static CMIBills.MerchantConfiguration.Permissions.MerchantConfigurationPermissions;

namespace CMIBills.POSAuthentication.Web.Pages.Terminals
{
    public abstract class CreateModalModelBase : AbpPageModel
    {

        [BindProperty]
        public TerminalCreateViewModel Terminal { get; set; }
        public List<SelectListItem> Actor { get; set; }
        public List<SelectListItem> Pdv { get; set; }
        public List<SelectListItem> TerminalBrand { get; set; }
        public List<SelectListItem> TerminalModel { get; set; }
        public List<SelectListItem> TerminalOpSys { get; set; }
        public List<SelectListItem> TerminalStatus { get; set; }
        public List<SelectListItem> TerminalType { get; set; }
        public List<SelectListItem> TerminalCapacity { get; set; }
        public List<SelectListItem> Parent { get; set; }
        public List<SelectListItem> BillGroup { get; set; }
        public List<SelectListItem> Bills { get; set; }
        //public List<string> SelectedRoles { get; set; } = new();

        protected ITerminalsAppService _terminalsAppService;
        protected IActorsAppService _actorsAppService;
        protected IPointsOfServicesAppService _pdvAppService;
        protected ITerminalBrandsAppService _terminalBrandsAppService;
        protected ITerminalModelsAppService _terminalModelsAppService;
        protected ITerminalOperatingSystemsAppService _terminalOpSysAppService;
        protected ITerminalStatusesAppService _terminalStatusAppService;
        protected ITerminalTypesAppService _terminalTypesAppService;
        protected ITerminalCapacitiesAppService _terminalCapacitiesAppService;
        protected IBillGroupsAppService _billGroupsAppService;
        protected IBillsAppService _billsAppService;

        public CreateModalModelBase(ITerminalsAppService terminalsAppService,
            IActorsAppService actorsAppService,
            IPointsOfServicesAppService pdvAppService,
            ITerminalBrandsAppService terminalBrandsAppService,
            ITerminalModelsAppService terminalModelsAppService,
            ITerminalOperatingSystemsAppService terminalOpeSysAppService,
            ITerminalStatusesAppService terminalStatusAppService,
            ITerminalTypesAppService terminalTypesAppService,
            ITerminalCapacitiesAppService terminalCapacitiesAppService,
            IBillGroupsAppService billGroupsAppService,
            IBillsAppService billsAppService
            )
        {
            _terminalsAppService = terminalsAppService;
            _actorsAppService = actorsAppService;
            _pdvAppService = pdvAppService;  
            _terminalBrandsAppService = terminalBrandsAppService;
            _terminalModelsAppService = terminalModelsAppService;
            _terminalOpSysAppService = terminalOpeSysAppService;
            _terminalStatusAppService = terminalStatusAppService;
            _terminalCapacitiesAppService = terminalCapacitiesAppService;
            _terminalTypesAppService = terminalTypesAppService;
            _billGroupsAppService = billGroupsAppService;
            _billsAppService = billsAppService;

            Terminal = new();
        }

        public virtual async Task OnGetAsync()
        {
            Terminal = new TerminalCreateViewModel();

            Pdv = BuildSelectList(
                (await _pdvAppService.GetListWithActorAsync(new GetPointsOfServiceWithActorInput())).Items,
                t => t.Actor?.Name ?? t.Id.ToString(),
                t => t.Id.ToString()
            );

            TerminalBrand = BuildSelectList(
                (await _terminalBrandsAppService.GetListAsync(new GetTerminalBrandsInput())).Items,
                t => t.Name,
                t => t.Id.ToString()
            );
            TerminalModel = new List<SelectListItem>();

            TerminalOpSys = BuildSelectList(
                (await _terminalOpSysAppService.GetListAsync(new GetTerminalOperatingSystemsInput())).Items,
                t => t.Name,
                t => t.Id.ToString()
            );

            TerminalStatus = BuildSelectList(
                (await _terminalStatusAppService.GetListAsync(new GetTerminalStatusesInput())).Items,
                t => t.Label,
                t => t.Id.ToString()
            );

            TerminalType = BuildSelectList(
                (await _terminalTypesAppService.GetListAsync(new GetTerminalTypesInput())).Items,
                t => t.Name,
                t => t.Id.ToString()
            );

            TerminalCapacity = BuildSelectList(
                (await _terminalCapacitiesAppService.GetListAsync(new GetTerminalCapacitiesInput())).Items,
                t => t.Name,
                t => t.Id.ToString()
            );

            Parent = BuildSelectList(
                (await _actorsAppService.GetListAsync(new GetActorsInput())).Items,
                t => t.Name,
                t => t.Id.ToString()
            );

            BillGroup = BuildSelectList(
                (await _billGroupsAppService.GetListAsync(new GetBillGroupsInput())).Items,
                t => t.Name,
                t => t.Code
            );

            Bills = BuildSelectList(
                (await _billsAppService.GetListAsync(new GetBillsInput())).Items,
                t => t.Name,
                t => t.Id.ToString()
            );
        }


        public virtual async Task<IActionResult> OnPostAsync()
        {
            var dto = ObjectMapper.Map<TerminalCreateViewModel, CreateTerminalWithActorDto>(Terminal);
            
            if (string.IsNullOrWhiteSpace(dto.ActorCode))
                dto.ActorCode = Guid.NewGuid().ToString("N").Substring(0, 8);

            // If multi-select is used, take the first selected value for now
            //if ((Terminal.BillGroupIds?.Any() ?? false))
            //{
            //    dto.BillGroupId = Terminal.BillGroupIds.FirstOrDefault();
            //}

            // Debug log
            Logger.LogInformation($"[CreateTerminal] BillGroupId from form: '{Terminal.BillGroupId}', mapped: '{dto.BillGroupId}'");

            // Validation: BillGroupId est requis
            if (string.IsNullOrWhiteSpace(dto.BillGroupId))
            {
                ModelState.AddModelError("Terminal.BillGroupId", "BillGroup est requis");
                return BadRequest(ModelState);
            }

            await _terminalsAppService.CreateWithActorAsync(dto);
            return NoContent();
        }
        public async Task<JsonResult> OnGetModelsByBrandAsync(Guid brandId)
        {
            var models = await _terminalModelsAppService.GetListAsync(
                new GetTerminalModelsInput { TerminalBrandId = brandId }
            );

            var result = models.Items
                .Select(x => new { id = x.Id, name = x.ModelName })
                .ToList();

            return new JsonResult(result);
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



    public class TerminalCreateViewModel : CreateTerminalWithActorDto
    {
        public List<string> Bills { get; set; } = new();
    }
}