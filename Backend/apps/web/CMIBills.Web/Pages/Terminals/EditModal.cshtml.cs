using CMIBills.MerchantConfiguration.Actors;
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
using Pipelines.Sockets.Unofficial.Arenas;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using static CMIBills.MerchantConfiguration.Permissions.MerchantConfigurationPermissions;

namespace CMIBills.POSAuthentication.Web.Pages.Terminals
{
    public abstract class EditModalModelBase : AbpPageModel
    {
        [HiddenInput]
        [BindProperty(SupportsGet = true)]
        public Guid Id { get; set; }

        [BindProperty]
        public TerminalUpdateViewModel Terminal { get; set; }
        public List<SelectListItem> Actor { get; set; }
        public List<SelectListItem> Pdv { get; set; }
        public List<SelectListItem> TerminalBrand { get; set; }
        public List<SelectListItem> TerminalModel { get; set; }
        public List<SelectListItem> TerminalOpSys { get; set; }
        public List<SelectListItem> TerminalStatus { get; set; }
        public List<SelectListItem> TerminalType { get; set; }
        public List<SelectListItem> TerminalCapacity { get; set; }
        public List<SelectListItem> Parent { get; set; }

        protected ITerminalsAppService _terminalsAppService;
        protected IActorsAppService _actorsAppService;
        protected IPointsOfServicesAppService _pdvAppService;
        protected ITerminalBrandsAppService _terminalBrandsAppService;
        protected ITerminalModelsAppService _terminalModelsAppService;
        protected ITerminalOperatingSystemsAppService _terminalOpSysAppService;
        protected ITerminalStatusesAppService _terminalStatusAppService;
        protected ITerminalTypesAppService _terminalTypesAppService;
        protected ITerminalCapacitiesAppService _terminalCapacitiesAppService;

        public EditModalModelBase(ITerminalsAppService terminalsAppService,
            IActorsAppService actorsAppService,
            IPointsOfServicesAppService pdvAppService,
            ITerminalBrandsAppService terminalBrandsAppService,
            ITerminalModelsAppService terminalModelsAppService,
            ITerminalOperatingSystemsAppService terminalOpeSysAppService,
            ITerminalStatusesAppService terminalStatusAppService,
            ITerminalTypesAppService terminalTypesAppService,
            ITerminalCapacitiesAppService terminalCapacitiesAppService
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

            Terminal = new();
        }

        public virtual async Task OnGetAsync()
        {
            var terminalWithActor = await _terminalsAppService.GetTerminalWithActorAsync(Id);
            Terminal = ObjectMapper.Map<TerminalWithActorDto, TerminalUpdateViewModel>(terminalWithActor);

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

            // Load models for the current brand
            TerminalModel = new List<SelectListItem>();
            if (Terminal.TerminalBrandId != Guid.Empty)
            {
                var models = await _terminalModelsAppService.GetListAsync(
                    new GetTerminalModelsInput { TerminalBrandId = Terminal.TerminalBrandId }
                );
                TerminalModel = BuildSelectList(models.Items, x => x.ModelName, x => x.Id.ToString());
            }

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
        }

        public virtual async Task<NoContentResult> OnPostAsync()
        {
            await _terminalsAppService.UpdateWithActorAsync(Id, ObjectMapper.Map<TerminalUpdateViewModel, UpdateTerminalWithActorDto>(Terminal));
            return NoContent();
        }

        public async Task<JsonResult> OnGetPdvsByActorAsync(Guid actorId)
        {
            var pdvs = await _pdvAppService.GetListWithActorAsync(new GetPointsOfServiceWithActorInput
            {
                ActorId = actorId
            });

            var result = pdvs.Items
                .Select(x => new { id = x.Id, name = x.Actor?.Name ?? x.Id.ToString() })
                .ToList();

            return new JsonResult(result);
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

    public class TerminalUpdateViewModel : UpdateTerminalWithActorDto
    {
        public string ActorName { get; set; }
        public string ActorCode { get; set; }
        public string ActorDescription { get; set; }
        public bool ActorIsActive { get; set; }
    }
}