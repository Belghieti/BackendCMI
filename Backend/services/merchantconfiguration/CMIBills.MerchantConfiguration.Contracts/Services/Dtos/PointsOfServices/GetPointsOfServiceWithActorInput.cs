using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;

namespace CMIBills.MerchantConfiguration.Services.Dtos.PointsOfServices
{
    public class GetPointsOfServiceWithActorInput : PagedAndSortedResultRequestDto
    {
        public string? FilterText { get; set; }
        public string? Name { get; set; }
        public string? Code { get; set; }
        public string? Description { get; set; }
        public bool? IsActive { get; set; }

        public Guid? ActorId { get; set; }
        public Guid? PdvTypeId { get; set; }
        public string? OperatingHours { get; set; }
        public string? Timezone { get; set; }
        public decimal? MaxDailyLimitMin { get; set; }
        public decimal? MaxDailyLimitMax { get; set; }
        public decimal? MaxMonthlyLimitMin { get; set; }
        public decimal? MaxMonthlyLimitMax { get; set; }
        public decimal? CurrentDailyVolumeMin { get; set; }
        public decimal? CurrentDailyVolumeMax { get; set; }
        public decimal? CurrentMonthlyVolumeMin { get; set; }
        public decimal? CurrentMonthlyVolumeMax { get; set; }
        public double? LatitudeMin { get; set; }
        public double? LatitudeMax { get; set; }
        public double? LongitudeMin { get; set; }
        public double? LongitudeMax { get; set; }
        public int? GeofenceRadiusMin { get; set; }
        public int? GeofenceRadiusMax { get; set; }
        public string? MaintenanceSchedule { get; set; }
        public DateTime? LastMaintenanceDateMin { get; set; }
        public DateTime? LastMaintenanceDateMax { get; set; }
        public DateTime? NextMaintenanceDateMin { get; set; }
        public DateTime? NextMaintenanceDateMax { get; set; }
        public Guid? ParentActorId { get; set; }

        public GetPointsOfServiceWithActorInput()
        {

        }
    }
}
