using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace CMIBills.MerchantConfiguration.PointsOfServices
{
    public partial interface IPointsOfServiceRepository : IRepository<PointsOfService, Guid>
    {
        Task<List<PointsOfService>> GetListAsync(
            string? filterText = null,
            Guid? actorId = null,
            Guid? pdvTypeId = null,
            string? operatingHours = null,
            string? timezone = null,
            decimal? maxDailyLimitMin = null,
            decimal? maxDailyLimitMax = null,
            decimal? maxMonthlyLimitMin = null,
            decimal? maxMonthlyLimitMax = null,
            decimal? currentDailyVolumeMin = null,
            decimal? currentDailyVolumeMax = null,
            decimal? currentMonthlyVolumeMin = null,
            decimal? currentMonthlyVolumeMax = null,
            double? latitudeMin = null,
            double? latitudeMax = null,
            double? longitudeMin = null,
            double? longitudeMax = null,
            int? geofenceRadiusMin = null,
            int? geofenceRadiusMax = null,
            string? maintenanceSchedule = null,
            DateTime? lastMaintenanceDateMin = null,
            DateTime? lastMaintenanceDateMax = null,
            DateTime? nextMaintenanceDateMin = null,
            DateTime? nextMaintenanceDateMax = null,
            Guid? parentActorId = null,
            string? sorting = null,
            int maxResultCount = int.MaxValue,
            int skipCount = 0,
            CancellationToken cancellationToken = default
        );

        Task<long> GetCountAsync(
            string? filterText = null,
            Guid? actorId = null,
            Guid? pdvTypeId = null,
            string? operatingHours = null,
            string? timezone = null,
            decimal? maxDailyLimitMin = null,
            decimal? maxDailyLimitMax = null,
            decimal? maxMonthlyLimitMin = null,
            decimal? maxMonthlyLimitMax = null,
            decimal? currentDailyVolumeMin = null,
            decimal? currentDailyVolumeMax = null,
            decimal? currentMonthlyVolumeMin = null,
            decimal? currentMonthlyVolumeMax = null,
            double? latitudeMin = null,
            double? latitudeMax = null,
            double? longitudeMin = null,
            double? longitudeMax = null,
            int? geofenceRadiusMin = null,
            int? geofenceRadiusMax = null,
            string? maintenanceSchedule = null,
            DateTime? lastMaintenanceDateMin = null,
            DateTime? lastMaintenanceDateMax = null,
            DateTime? nextMaintenanceDateMin = null,
            DateTime? nextMaintenanceDateMax = null,
            Guid? parentActorId = null,
            CancellationToken cancellationToken = default);
    }
}