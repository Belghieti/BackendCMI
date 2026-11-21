using System;
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;
using CMIBills.MerchantConfiguration.PointsOfServices;

namespace CMIBills.MerchantConfiguration.Services.Dtos.PointsOfServices
{
    public abstract class PointsOfServiceCreateDtoBase
    {
        public Guid ActorId { get; set; }
        public Guid PdvTypeId { get; set; }
        [Required]
        [StringLength(PointsOfServiceConsts.OperatingHoursMaxLength)]
        public string OperatingHours { get; set; } = null!;
        [Required]
        [StringLength(PointsOfServiceConsts.TimezoneMaxLength)]
        public string Timezone { get; set; } = null!;
        [Required]
        public decimal MaxDailyLimit { get; set; }
        [Required]
        public decimal MaxMonthlyLimit { get; set; }
        [Required]
        public decimal CurrentDailyVolume { get; set; }
        [Required]
        public decimal CurrentMonthlyVolume { get; set; }
        [Required]
        public double Latitude { get; set; }
        [Required]
        public double Longitude { get; set; }
        [Required]
        public int GeofenceRadius { get; set; }
        [Required]
        [StringLength(PointsOfServiceConsts.MaintenanceScheduleMaxLength)]
        public string MaintenanceSchedule { get; set; } = null!;
        [Required]
        public DateTime LastMaintenanceDate { get; set; }
        [Required]
        public DateTime NextMaintenanceDate { get; set; }
        public Guid ParentActorId { get; set; }
    }
}