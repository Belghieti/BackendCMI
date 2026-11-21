using CMIBills.MerchantConfiguration.ActorRelations;
using CMIBills.MerchantConfiguration.ActorRelationTypes;
using CMIBills.MerchantConfiguration.Actors;
using CMIBills.MerchantConfiguration.ActorTypes;
using CMIBills.MerchantConfiguration.Consts;
using CMIBills.MerchantConfiguration.Data;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Dynamic.Core;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace CMIBills.MerchantConfiguration.PointsOfServices
{
    public class EfCorePointsOfServiceRepository : EfCorePointsOfServiceRepositoryBase, IPointsOfServiceRepository
    {
        public EfCorePointsOfServiceRepository(IDbContextProvider<MerchantConfigurationDbContext> dbContextProvider)
            : base(dbContextProvider)
        {
        }


        public virtual async Task<List<PointsOfService>> GetListByParentActorIdAsync(
            Guid parentActorId,
            CancellationToken cancellationToken = default)
        {
            var query = await GetQueryableAsync();

            return await query
                .Where(e => e.ParentActorId == parentActorId)
                .ToListAsync(GetCancellationToken(cancellationToken));
        }

        public virtual async Task<PointsOfService> GetByActorIdAsync(
            Guid actorId,
            CancellationToken cancellationToken = default)
        {
            var query = await GetQueryableAsync();

            return await query.FirstOrDefaultAsync(e => e.ActorId == actorId, GetCancellationToken(cancellationToken));
        }

        // W3 list-scoping overloads. Reuse the generated ApplyFilter, then push the actor-scope narrowing down as
        // a SQL IN (ActorId ∈ actorScope) so paging/sorting still happen in the database. A null actorScope leaves
        // the query unscoped (WhereIf skips it), so callers can pass a nullable scope uniformly.
        public virtual async Task<List<PointsOfService>> GetListAsync(
            IReadOnlyCollection<Guid>? actorScope,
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
            query = query.WhereIf(actorScope != null, e => actorScope!.Contains(e.ActorId));
            query = query.OrderBy(string.IsNullOrWhiteSpace(sorting) ? PointsOfServiceConsts.GetDefaultSorting(false) : sorting);
            return await query.PageBy(skipCount, maxResultCount).ToListAsync(GetCancellationToken(cancellationToken));
        }

        public virtual async Task<long> GetCountAsync(
            IReadOnlyCollection<Guid>? actorScope,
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
            query = query.WhereIf(actorScope != null, e => actorScope!.Contains(e.ActorId));
            return await query.LongCountAsync(GetCancellationToken(cancellationToken));
        }
    }
}