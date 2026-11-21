using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using JetBrains.Annotations;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;
using Volo.Abp.Data;

namespace CMIBills.MerchantConfiguration.PointsOfServices
{
    public abstract class PointsOfServiceManagerBase : DomainService
    {
        protected IPointsOfServiceRepository _pointsOfServiceRepository;

        public PointsOfServiceManagerBase(IPointsOfServiceRepository pointsOfServiceRepository)
        {
            _pointsOfServiceRepository = pointsOfServiceRepository;
        }

        public virtual async Task<PointsOfService> CreateAsync(
        Guid actorId, Guid pdvTypeId, string operatingHours, string timezone, decimal maxDailyLimit, decimal maxMonthlyLimit, decimal currentDailyVolume, decimal currentMonthlyVolume, double latitude, double longitude, int geofenceRadius, string maintenanceSchedule, DateTime lastMaintenanceDate, DateTime nextMaintenanceDate, Guid? parentActorId, string? billGroupId)
        {
            Check.NotNullOrWhiteSpace(operatingHours, nameof(operatingHours));
            Check.Length(operatingHours, nameof(operatingHours), PointsOfServiceConsts.OperatingHoursMaxLength);
            Check.NotNullOrWhiteSpace(timezone, nameof(timezone));
            Check.Length(timezone, nameof(timezone), PointsOfServiceConsts.TimezoneMaxLength);
            Check.NotNullOrWhiteSpace(maintenanceSchedule, nameof(maintenanceSchedule));
            Check.Length(maintenanceSchedule, nameof(maintenanceSchedule), PointsOfServiceConsts.MaintenanceScheduleMaxLength);
            Check.NotNull(lastMaintenanceDate, nameof(lastMaintenanceDate));
            Check.NotNull(nextMaintenanceDate, nameof(nextMaintenanceDate));

            var pointsOfService = new PointsOfService(
             GuidGenerator.Create(),
             actorId, pdvTypeId, operatingHours, timezone, maxDailyLimit, maxMonthlyLimit, currentDailyVolume, currentMonthlyVolume, latitude, longitude, geofenceRadius, maintenanceSchedule, lastMaintenanceDate, nextMaintenanceDate, parentActorId, billGroupId
             );

            return await _pointsOfServiceRepository.InsertAsync(pointsOfService);
        }

        public virtual async Task<PointsOfService> UpdateAsync(
            Guid id,
            Guid actorId, Guid pdvTypeId, string operatingHours, string timezone, decimal maxDailyLimit, decimal maxMonthlyLimit, decimal currentDailyVolume, decimal currentMonthlyVolume, double latitude, double longitude, int geofenceRadius, string maintenanceSchedule, DateTime lastMaintenanceDate, DateTime nextMaintenanceDate, Guid parentActorId, string? billGroupId, [CanBeNull] string? concurrencyStamp = null
        )
        {
            Check.NotNullOrWhiteSpace(operatingHours, nameof(operatingHours));
            Check.Length(operatingHours, nameof(operatingHours), PointsOfServiceConsts.OperatingHoursMaxLength);
            Check.NotNullOrWhiteSpace(timezone, nameof(timezone));
            Check.Length(timezone, nameof(timezone), PointsOfServiceConsts.TimezoneMaxLength);
            Check.NotNullOrWhiteSpace(maintenanceSchedule, nameof(maintenanceSchedule));
            Check.Length(maintenanceSchedule, nameof(maintenanceSchedule), PointsOfServiceConsts.MaintenanceScheduleMaxLength);
            Check.NotNull(lastMaintenanceDate, nameof(lastMaintenanceDate));
            Check.NotNull(nextMaintenanceDate, nameof(nextMaintenanceDate));

            var pointsOfService = await _pointsOfServiceRepository.GetAsync(id);

            pointsOfService.ActorId = actorId;
            pointsOfService.PdvTypeId = pdvTypeId;
            pointsOfService.OperatingHours = operatingHours;
            pointsOfService.Timezone = timezone;
            pointsOfService.MaxDailyLimit = maxDailyLimit;
            pointsOfService.MaxMonthlyLimit = maxMonthlyLimit;
            pointsOfService.CurrentDailyVolume = currentDailyVolume;
            pointsOfService.CurrentMonthlyVolume = currentMonthlyVolume;
            pointsOfService.Latitude = latitude;
            pointsOfService.Longitude = longitude;
            pointsOfService.GeofenceRadius = geofenceRadius;
            pointsOfService.MaintenanceSchedule = maintenanceSchedule;
            pointsOfService.LastMaintenanceDate = lastMaintenanceDate;
            pointsOfService.NextMaintenanceDate = nextMaintenanceDate;
            pointsOfService.ParentActorId = parentActorId;
            pointsOfService.BillGroupId = billGroupId;

            pointsOfService.SetConcurrencyStampIfNotNull(concurrencyStamp);
            return await _pointsOfServiceRepository.UpdateAsync(pointsOfService);
        }

    }
}