using System;
using System.Collections.Generic;

using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Entities;

namespace CMIBills.MerchantConfiguration.PointsOfServices
{
    public abstract class PointsOfServiceDtoBase : FullAuditedEntityDto<Guid>, IHasConcurrencyStamp
    {
        public Guid ActorId { get; set; }
        public Guid PdvTypeId { get; set; }
        public string OperatingHours { get; set; } = null!;
        public string Timezone { get; set; } = null!;
        public decimal MaxDailyLimit { get; set; }
        public decimal MaxMonthlyLimit { get; set; }
        public decimal CurrentDailyVolume { get; set; }
        public decimal CurrentMonthlyVolume { get; set; }
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public int GeofenceRadius { get; set; }
        public string MaintenanceSchedule { get; set; } = null!;
        public DateTime LastMaintenanceDate { get; set; }
        public DateTime NextMaintenanceDate { get; set; }
        public Guid ParentActorId { get; set; }

        public string ConcurrencyStamp { get; set; } = null!;

    }
}