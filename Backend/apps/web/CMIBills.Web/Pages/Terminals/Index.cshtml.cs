using CMIBills.MerchantConfiguration.Actors;
using CMIBills.MerchantConfiguration.TerminalBrands;
using CMIBills.MerchantConfiguration.TerminalCapacities;
using CMIBills.MerchantConfiguration.TerminalModels;
using CMIBills.MerchantConfiguration.TerminalOperatingSystems;
using CMIBills.MerchantConfiguration.TerminalStatuses;
using CMIBills.MerchantConfiguration.TerminalTypes;
using CMIBills.MerchantConfiguration.PointsOfServices;
using CMIBills.MerchantConfiguration.PdvTypes;
using CMIBills.MerchantConfiguration.Web.Services.ExcelExport;
using CMIBills.POSAuthentication.Shared;
using CMIBills.POSAuthentication.Terminals;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Collections.Generic;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.AspNetCore.Mvc.UI.Bootstrap.TagHelpers.Form;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.MerchantConfiguration.Services.Dtos.PointsOfServices;

namespace CMIBills.POSAuthentication.Web.Pages.Terminals
{
    public abstract class IndexModalModelBase : AbpPageModel
    {
        public string? ActorIdFilter { get; set; }
        public string? PdvIdFilter { get; set; }
        public string? ParentActorIdFilter { get; set; }
        public string? TerminalBrandIdFilter { get; set; }
        public string? TerminalModelIdFilter { get; set; }
        public string? TerminalOsIdFilter { get; set; }
        public string? TerminalTypeIdFilter { get; set; }
        public string? TerminalCapacityIdFilter { get; set; }
        public string? TerminalStatusIdFilter { get; set; }
        public string? SerialNumberFilter { get; set; }
        public string? MacAddressFilter { get; set; }
        public string? IpAddressFilter { get; set; }
        public DateTime? InstallationDateFilterMin { get; set; }

        public DateTime? InstallationDateFilterMax { get; set; }
        public DateTime? LastActivityFilterMin { get; set; }

        public DateTime? LastActivityFilterMax { get; set; }
        public int? BatteryLevelFilterMin { get; set; }

        public int? BatteryLevelFilterMax { get; set; }
        public int? SignalStrengthFilterMin { get; set; }

        public int? SignalStrengthFilterMax { get; set; }
        public double? TemperatureFilterMin { get; set; }

        public double? TemperatureFilterMax { get; set; }
        public long? UptimeFilterMin { get; set; }

        public long? UptimeFilterMax { get; set; }
        public DateTime? LastRebootTimeFilterMin { get; set; }

        public DateTime? LastRebootTimeFilterMax { get; set; }
        public string? ConfigurationHashFilter { get; set; }
        public string? ImprintFilter { get; set; }
        public string? PublicKeyFilter { get; set; }

        public Dictionary<Guid, string> ActorDictionary { get; set; } = new();
        public Dictionary<Guid, string> PdvDictionary { get; set; } = new();
        public Dictionary<Guid, string> TerminalBrandDictionary { get; set; } = new();
        public Dictionary<Guid, string> TerminalModelDictionary { get; set; } = new();
        public Dictionary<Guid, string> TerminalOsDictionary { get; set; } = new();
        public Dictionary<Guid, string> TerminalTypeDictionary { get; set; } = new();
        public Dictionary<Guid, string> TerminalCapacityDictionary { get; set; } = new();
        public Dictionary<Guid, string> TerminalStatusDictionary { get; set; } = new();

        protected ITerminalsAppService _terminalsAppService;
        protected IExportToExcelAppService _exportToExcelAppService;
        protected IActorsAppService _actorsAppService;
        protected ITerminalBrandsAppService _terminalBrandsAppService;
        protected ITerminalModelsAppService _terminalModelsAppService;
        protected ITerminalOperatingSystemsAppService _terminalOsAppService;
        protected ITerminalTypesAppService _terminalTypesAppService;
        protected ITerminalCapacitiesAppService _terminalCapacitiesAppService;
        protected ITerminalStatusesAppService _terminalStatusesAppService;
        protected IPointsOfServicesAppService _pointsOfServicesAppService;
        protected IPdvTypesAppService _pdvTypesAppService;

        public IndexModalModelBase(ITerminalsAppService terminalsAppService,
            IExportToExcelAppService exportToExcelAppService,
            IActorsAppService actorsAppService,
            ITerminalBrandsAppService terminalBrandsAppService,
            ITerminalModelsAppService terminalModelsAppService,
            ITerminalOperatingSystemsAppService terminalOsAppService,
            ITerminalTypesAppService terminalTypesAppService,
            ITerminalCapacitiesAppService terminalCapacitiesAppService,
            ITerminalStatusesAppService terminalStatusesAppService,
            IPointsOfServicesAppService pointsOfServicesAppService,
            IPdvTypesAppService pdvTypesAppService)
        {
            _terminalsAppService = terminalsAppService;
            _exportToExcelAppService = exportToExcelAppService;
            _actorsAppService = actorsAppService;
            _terminalBrandsAppService = terminalBrandsAppService;
            _terminalModelsAppService = terminalModelsAppService;
            _terminalOsAppService = terminalOsAppService;
            _terminalTypesAppService = terminalTypesAppService;
            _terminalCapacitiesAppService = terminalCapacitiesAppService;
            _terminalStatusesAppService = terminalStatusesAppService;
            _pointsOfServicesAppService = pointsOfServicesAppService;
            _pdvTypesAppService = pdvTypesAppService;
        }

        public virtual async Task OnGetAsync()
        {
            var actors = await _actorsAppService.GetListAsync(new GetActorsInput());
            ActorDictionary = actors.Items.ToDictionary(x => x.Id, x => x.Name);
            var terminalBrands = await _terminalBrandsAppService.GetListAsync(new GetTerminalBrandsInput());
            TerminalBrandDictionary = terminalBrands.Items.ToDictionary(x => x.Id, x => x.Name);
            var terminalModels = await _terminalModelsAppService.GetListAsync(new GetTerminalModelsInput());
            TerminalModelDictionary = terminalModels.Items.ToDictionary(x => x.Id, x => x.ModelName);
            var terminalOperatingSystems = await _terminalOsAppService.GetListAsync(new GetTerminalOperatingSystemsInput());
            TerminalOsDictionary = terminalOperatingSystems.Items.ToDictionary(x => x.Id, x => x.Name);
            var terminalTypes = await _terminalTypesAppService.GetListAsync(new GetTerminalTypesInput());
            TerminalTypeDictionary = terminalTypes.Items.ToDictionary(x => x.Id, x => x.Name);
            var terminalCapacities = await _terminalCapacitiesAppService.GetListAsync(new GetTerminalCapacitiesInput());
            TerminalCapacityDictionary = terminalCapacities.Items.ToDictionary(x => x.Id, x => x.Name);
            var terminalStatuses = await _terminalStatusesAppService.GetListAsync(new GetTerminalStatusesInput());
            TerminalStatusDictionary = terminalStatuses.Items.ToDictionary(x => x.Id, x => x.Label);
            
            // Build PDV dictionary: POS Id -> Display Name (ActorName)
            var posList = await _pointsOfServicesAppService.GetListWithActorAsync(new GetPointsOfServiceWithActorInput
            {
                MaxResultCount = LimitedResultRequestDto.MaxMaxResultCount
            });
            var pdvTypeList = await _pdvTypesAppService.GetListAsync(new GetPdvTypesInput());
            var pdvTypeDict = pdvTypeList.Items.ToDictionary(x => x.Id, x => string.IsNullOrWhiteSpace(x.Label) ? x.Id.ToString() : x.Label);
            PdvDictionary = posList.Items.ToDictionary(
                x => x.Id,
                x => ($"{(ActorDictionary.ContainsKey(x.ActorId) ? ActorDictionary[x.ActorId] : x.ActorId.ToString())}")
            );


        }

        public async Task<IActionResult> OnGetExportAsync()
        {
            var headers = new List<string>
            {
                "ActorId","PdvId","TerminalBrandId","TerminalModelId","TerminalOsId","TerminalTypeId","TerminalCapacityId","TerminalStatusId","SerialNumber","MacAddress","IpAddress","InstallationDate","LastActivity","BatteryLevel","SignalStrength","Temperature","Uptime","LastRebootTime","ConfigurationHash","Imprint","PublicKey","ParentActorId"
            };

            var rows = new List<IList<string>>();

            var pageSize = 1000;
            var skip = 0;
            while (true)
            {
                var input = new GetTerminalsInput
                {
                    MaxResultCount = pageSize,
                    SkipCount = skip
                };

                var result = await _terminalsAppService.GetListAsync(input);
                foreach (var t in result.Items)
                {
                    rows.Add(new List<string>
                    {
                        t.ActorId.ToString(),
                        t.PdvId.ToString(),
                        t.TerminalBrandId.ToString(),
                        t.TerminalModelId.ToString(),
                        t.TerminalOsId.ToString(),
                        t.TerminalTypeId.ToString(),
                        t.TerminalCapacityId.ToString(),
                        t.TerminalStatusId.ToString(),
                        t.SerialNumber,
                        t.MacAddress ?? string.Empty,
                        t.IpAddress ?? string.Empty,
                        t.InstallationDate.ToString("yyyy-MM-dd"),
                        t.LastActivity.ToString("yyyy-MM-dd"),
                        t.BatteryLevel.ToString(),
                        t.SignalStrength.ToString(),
                        t.Temperature.ToString(),
                        t.Uptime.ToString(),
                        t.LastRebootTime.ToString("yyyy-MM-dd"),
                        t.ConfigurationHash,
                        t.Imprint,
                        t.PublicKey,
                        t.ParentActorId.ToString()
                    });
                }

                if (result.Items.Count < pageSize)
                {
                    break;
                }
                skip += pageSize;
            }

            var excelBytes = ExcelFileGenerator.GenerateExcelFile("Terminals", headers, rows);
            var fileName = $"Terminals_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";

            return File(excelBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
        }
    }
}