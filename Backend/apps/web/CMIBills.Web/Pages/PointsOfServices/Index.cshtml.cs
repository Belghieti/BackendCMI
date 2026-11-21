using CMIBills.MerchantConfiguration.Actors;
using CMIBills.MerchantConfiguration.PdvTypes;
using CMIBills.MerchantConfiguration.PointsOfServices;
using CMIBills.MerchantConfiguration.Shared;
using CMIBills.MerchantConfiguration.Web.Services.ExcelExport;
using CMIBills.POSAuthentication.Terminals;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.AspNetCore.Mvc.UI.Bootstrap.TagHelpers.Form;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;

namespace CMIBills.MerchantConfiguration.Web.Pages.PointsOfServices
{
    public abstract class IndexModelBase : AbpPageModel
    {
        public Dictionary<Guid, string> ActorDictionary { get; set; } = new();
        public Dictionary<Guid, string> PdvTypeDictionary { get; set; } = new();
        public List<SelectListItem> ActorSelectList { get; set; } = new();
        public List<SelectListItem> PdvTypeSelectList { get; set; } = new();
        public List<SelectListItem> ParentSelectList { get; set; } = new();

        public string? ActorIdFilter { get; set; }
        public string? PdvTypeIdFilter { get; set; }
        public string? OperatingHoursFilter { get; set; }
        public string? TimezoneFilter { get; set; }
        public decimal? MaxDailyLimitFilterMin { get; set; }

        public decimal? MaxDailyLimitFilterMax { get; set; }
        public decimal? MaxMonthlyLimitFilterMin { get; set; }

        public decimal? MaxMonthlyLimitFilterMax { get; set; }
        public decimal? CurrentDailyVolumeFilterMin { get; set; }

        public decimal? CurrentDailyVolumeFilterMax { get; set; }
        public decimal? CurrentMonthlyVolumeFilterMin { get; set; }

        public decimal? CurrentMonthlyVolumeFilterMax { get; set; }
        public double? LatitudeFilterMin { get; set; }

        public double? LatitudeFilterMax { get; set; }
        public double? LongitudeFilterMin { get; set; }

        public double? LongitudeFilterMax { get; set; }
        public int? GeofenceRadiusFilterMin { get; set; }

        public int? GeofenceRadiusFilterMax { get; set; }
        public string? MaintenanceScheduleFilter { get; set; }
        public DateTime? LastMaintenanceDateFilterMin { get; set; }

        public DateTime? LastMaintenanceDateFilterMax { get; set; }
        public DateTime? NextMaintenanceDateFilterMin { get; set; }

        public DateTime? NextMaintenanceDateFilterMax { get; set; }
        public string? ParentActorIdFilter { get; set; }
        public string? ParentCompanyIdFilter { get; set; }

        protected IPointsOfServicesAppService _pointsOfServicesAppService;
        protected IActorsAppService _actorsAppService;
        protected IPdvTypesAppService _pdvTypesAppService;
        protected IExportToExcelAppService _exportToExcelAppService;

        public IndexModelBase(IPointsOfServicesAppService pointsOfServicesAppService,
            IActorsAppService actorsAppService,
            IPdvTypesAppService pdvTypesAppService,
            IExportToExcelAppService exportToExcelAppService)
        {
            _pointsOfServicesAppService = pointsOfServicesAppService;
            _actorsAppService = actorsAppService;
            _pdvTypesAppService = pdvTypesAppService;
            _exportToExcelAppService = exportToExcelAppService;
        }

        public virtual async Task OnGetAsync()
        {
            var actors = await _actorsAppService.GetListAsync(new GetActorsInput());
            ActorDictionary = actors.Items.ToDictionary(x => x.Id, x => x.Name);
            
            // Créer les listes de sélection pour les filtres
            ActorSelectList = new List<SelectListItem>
            {
                new SelectListItem("Tous les acteurs", "", string.IsNullOrEmpty(ActorIdFilter))
            };
            ActorSelectList.AddRange(actors.Items.Select(x => new SelectListItem(x.Name, x.Id.ToString(), ActorIdFilter == x.Id.ToString())));

            var PdvType = await _pdvTypesAppService.GetListAsync(new GetPdvTypesInput());
            PdvTypeDictionary = PdvType.Items.ToDictionary(x => x.Id, x => x.Label);

            PdvTypeSelectList = new List<SelectListItem>
            {
                new SelectListItem("Tous les types de Pdv", "", string.IsNullOrEmpty(PdvTypeIdFilter))
            };
            PdvTypeSelectList.AddRange(PdvType.Items.Select(x => new SelectListItem(x.Label, x.Id.ToString(), PdvTypeIdFilter == x.Id.ToString())));

            ParentSelectList = new List<SelectListItem>
            {
                new SelectListItem("Tous les parents", "", string.IsNullOrEmpty(ParentCompanyIdFilter))
            };
            ParentSelectList.AddRange(actors.Items.Select(x => new SelectListItem(x.Name, x.Id.ToString(), ParentCompanyIdFilter == x.Id.ToString())));
        }

        public async Task<IActionResult> OnGetExportAsync()
        {
            var headers = new List<string>
            {
                "ActorId", "PdvTypeId", "OperatingHours", "Timezone", "MaxDailyLimit", "MaxMonthlyLimit", 
                "CurrentDailyVolume", "CurrentMonthlyVolume", "Latitude", "Longitude", "GeofenceRadius", 
                "MaintenanceSchedule", "LastMaintenanceDate", "NextMaintenanceDate", "ParentActorId"
            };

            var rows = new List<IList<string>>();

            var pageSize = 1000;
            var skip = 0;
            while (true)
            {
                var input = new GetPointsOfServicesInput
                {
                    MaxResultCount = pageSize,
                    SkipCount = skip
                };

                var result = await _pointsOfServicesAppService.GetListAsync(input);
                foreach (var pos in result.Items)
                {
                    rows.Add(new List<string>
                    {
                        pos.ActorId.ToString(),
                        pos.PdvTypeId.ToString(),
                        pos.OperatingHours ?? string.Empty,
                        pos.Timezone ?? string.Empty,
                        pos.MaxDailyLimit.ToString(),
                        pos.MaxMonthlyLimit.ToString(),
                        pos.CurrentDailyVolume.ToString(),
                        pos.CurrentMonthlyVolume.ToString(),
                        pos.Latitude.ToString(),
                        pos.Longitude.ToString(),
                        pos.GeofenceRadius.ToString(),
                        pos.MaintenanceSchedule ?? string.Empty,
                        pos.LastMaintenanceDate != DateTime.MinValue ? pos.LastMaintenanceDate.ToString("yyyy-MM-dd") : string.Empty,
                        pos.NextMaintenanceDate != DateTime.MinValue ? pos.NextMaintenanceDate.ToString("yyyy-MM-dd") : string.Empty,
                        pos.ParentActorId != Guid.Empty ? pos.ParentActorId.ToString() : string.Empty
                    });
                }

                if (result.Items.Count < pageSize)
                {
                    break;
                }
                skip += pageSize;
            }

            var excelBytes = ExcelFileGenerator.GenerateExcelFile("PointsOfServices", headers, rows);
            var fileName = $"PointsOfServices_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";

            return File(excelBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
        }

    }
}