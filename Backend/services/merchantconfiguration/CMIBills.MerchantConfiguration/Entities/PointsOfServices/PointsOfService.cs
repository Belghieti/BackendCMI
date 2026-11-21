using System;
using System.Linq;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;
using JetBrains.Annotations;

using Volo.Abp;

namespace CMIBills.MerchantConfiguration.PointsOfServices
{
    public abstract class PointsOfServiceBase : FullAuditedAggregateRoot<Guid>, IMultiTenant
    {
        public virtual Guid? TenantId { get; set; }

        public virtual Guid ActorId { get; set; }

        public virtual Guid PdvTypeId { get; set; }

        [NotNull]
        public virtual string OperatingHours { get; set; }

        [NotNull]
        public virtual string Timezone { get; set; }

        public virtual decimal MaxDailyLimit { get; set; }

        public virtual decimal MaxMonthlyLimit { get; set; }

        public virtual decimal CurrentDailyVolume { get; set; }

        public virtual decimal CurrentMonthlyVolume { get; set; }

        public virtual double Latitude { get; set; }

        public virtual double Longitude { get; set; }

        public virtual int GeofenceRadius { get; set; }

        [NotNull]
        public virtual string MaintenanceSchedule { get; set; }

        public virtual DateTime LastMaintenanceDate { get; set; }

        public virtual DateTime NextMaintenanceDate { get; set; }

        public virtual Guid? ParentActorId { get; set; }

        protected PointsOfServiceBase()
        {

        }

        public PointsOfServiceBase(Guid id, Guid actorId, Guid pdvTypeId, string operatingHours, string timezone, decimal maxDailyLimit, decimal maxMonthlyLimit, decimal currentDailyVolume, decimal currentMonthlyVolume, double latitude, double longitude, int geofenceRadius, string maintenanceSchedule, DateTime lastMaintenanceDate, DateTime nextMaintenanceDate, Guid? parentActorId)
        {

            Id = id;
            Check.NotNull(operatingHours, nameof(operatingHours));
            Check.Length(operatingHours, nameof(operatingHours), PointsOfServiceConsts.OperatingHoursMaxLength, 0);
            Check.NotNull(timezone, nameof(timezone));
            Check.Length(timezone, nameof(timezone), PointsOfServiceConsts.TimezoneMaxLength, 0);
            Check.NotNull(maintenanceSchedule, nameof(maintenanceSchedule));
            Check.Length(maintenanceSchedule, nameof(maintenanceSchedule), PointsOfServiceConsts.MaintenanceScheduleMaxLength, 0);
            ActorId = actorId;
            PdvTypeId = pdvTypeId;
            OperatingHours = operatingHours;
            Timezone = timezone;
            MaxDailyLimit = maxDailyLimit;
            MaxMonthlyLimit = maxMonthlyLimit;
            CurrentDailyVolume = currentDailyVolume;
            CurrentMonthlyVolume = currentMonthlyVolume;
            Latitude = latitude;
            Longitude = longitude;
            GeofenceRadius = geofenceRadius;
            MaintenanceSchedule = maintenanceSchedule;
            LastMaintenanceDate = lastMaintenanceDate;
            NextMaintenanceDate = nextMaintenanceDate;
            ParentActorId = parentActorId;
        }

    }
}