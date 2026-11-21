using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Dynamic.Core;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;
using CMIBills.MerchantConfiguration.Data;

namespace CMIBills.MerchantConfiguration.PointsOfServices
{
    public abstract class EfCorePointsOfServiceRepositoryBase : EfCoreRepository<MerchantConfigurationDbContext, PointsOfService, Guid>
    {
        public EfCorePointsOfServiceRepositoryBase(IDbContextProvider<MerchantConfigurationDbContext> dbContextProvider)
            : base(dbContextProvider)
        {

        }

        public virtual async Task<List<PointsOfService>> GetListAsync(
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
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter((await GetQueryableAsync()), filterText, actorId, pdvTypeId, operatingHours, timezone, maxDailyLimitMin, maxDailyLimitMax, maxMonthlyLimitMin, maxMonthlyLimitMax, currentDailyVolumeMin, currentDailyVolumeMax, currentMonthlyVolumeMin, currentMonthlyVolumeMax, latitudeMin, latitudeMax, longitudeMin, longitudeMax, geofenceRadiusMin, geofenceRadiusMax, maintenanceSchedule, lastMaintenanceDateMin, lastMaintenanceDateMax, nextMaintenanceDateMin, nextMaintenanceDateMax, parentActorId);
            query = query.OrderBy(string.IsNullOrWhiteSpace(sorting) ? PointsOfServiceConsts.GetDefaultSorting(false) : sorting);
            return await query.PageBy(skipCount, maxResultCount).ToListAsync(cancellationToken);
        }

        public virtual async Task<long> GetCountAsync(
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
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter((await GetDbSetAsync()), filterText, actorId, pdvTypeId, operatingHours, timezone, maxDailyLimitMin, maxDailyLimitMax, maxMonthlyLimitMin, maxMonthlyLimitMax, currentDailyVolumeMin, currentDailyVolumeMax, currentMonthlyVolumeMin, currentMonthlyVolumeMax, latitudeMin, latitudeMax, longitudeMin, longitudeMax, geofenceRadiusMin, geofenceRadiusMax, maintenanceSchedule, lastMaintenanceDateMin, lastMaintenanceDateMax, nextMaintenanceDateMin, nextMaintenanceDateMax, parentActorId);
            return await query.LongCountAsync(GetCancellationToken(cancellationToken));
        }

        protected virtual IQueryable<PointsOfService> ApplyFilter(
            IQueryable<PointsOfService> query,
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
            Guid? parentActorId = null)
        {
            return query
                    .WhereIf(!string.IsNullOrWhiteSpace(filterText), e => e.OperatingHours!.Contains(filterText!) || e.Timezone!.Contains(filterText!) || e.MaintenanceSchedule!.Contains(filterText!))
                    .WhereIf(actorId.HasValue, e => e.ActorId == actorId)
                    .WhereIf(pdvTypeId.HasValue, e => e.PdvTypeId == pdvTypeId)
                    .WhereIf(!string.IsNullOrWhiteSpace(operatingHours), e => e.OperatingHours.Contains(operatingHours))
                    .WhereIf(!string.IsNullOrWhiteSpace(timezone), e => e.Timezone.Contains(timezone))
                    .WhereIf(maxDailyLimitMin.HasValue, e => e.MaxDailyLimit >= maxDailyLimitMin!.Value)
                    .WhereIf(maxDailyLimitMax.HasValue, e => e.MaxDailyLimit <= maxDailyLimitMax!.Value)
                    .WhereIf(maxMonthlyLimitMin.HasValue, e => e.MaxMonthlyLimit >= maxMonthlyLimitMin!.Value)
                    .WhereIf(maxMonthlyLimitMax.HasValue, e => e.MaxMonthlyLimit <= maxMonthlyLimitMax!.Value)
                    .WhereIf(currentDailyVolumeMin.HasValue, e => e.CurrentDailyVolume >= currentDailyVolumeMin!.Value)
                    .WhereIf(currentDailyVolumeMax.HasValue, e => e.CurrentDailyVolume <= currentDailyVolumeMax!.Value)
                    .WhereIf(currentMonthlyVolumeMin.HasValue, e => e.CurrentMonthlyVolume >= currentMonthlyVolumeMin!.Value)
                    .WhereIf(currentMonthlyVolumeMax.HasValue, e => e.CurrentMonthlyVolume <= currentMonthlyVolumeMax!.Value)
                    .WhereIf(latitudeMin.HasValue, e => e.Latitude >= latitudeMin!.Value)
                    .WhereIf(latitudeMax.HasValue, e => e.Latitude <= latitudeMax!.Value)
                    .WhereIf(longitudeMin.HasValue, e => e.Longitude >= longitudeMin!.Value)
                    .WhereIf(longitudeMax.HasValue, e => e.Longitude <= longitudeMax!.Value)
                    .WhereIf(geofenceRadiusMin.HasValue, e => e.GeofenceRadius >= geofenceRadiusMin!.Value)
                    .WhereIf(geofenceRadiusMax.HasValue, e => e.GeofenceRadius <= geofenceRadiusMax!.Value)
                    .WhereIf(!string.IsNullOrWhiteSpace(maintenanceSchedule), e => e.MaintenanceSchedule.Contains(maintenanceSchedule))
                    .WhereIf(lastMaintenanceDateMin.HasValue, e => e.LastMaintenanceDate >= lastMaintenanceDateMin!.Value)
                    .WhereIf(lastMaintenanceDateMax.HasValue, e => e.LastMaintenanceDate <= lastMaintenanceDateMax!.Value)
                    .WhereIf(nextMaintenanceDateMin.HasValue, e => e.NextMaintenanceDate >= nextMaintenanceDateMin!.Value)
                    .WhereIf(nextMaintenanceDateMax.HasValue, e => e.NextMaintenanceDate <= nextMaintenanceDateMax!.Value)
                    .WhereIf(parentActorId.HasValue, e => e.ParentActorId == parentActorId);
        }
    }
}