namespace CMIBills.MerchantConfiguration.PointsOfServices
{
    public partial interface IPointsOfServiceRepository
    {
        Task<List<PointsOfService>> GetListByParentActorIdAsync(
            Guid parentActorId,
            CancellationToken cancellationToken = default);

        Task<PointsOfService> GetByActorIdAsync(
            Guid actorId,
            CancellationToken cancellationToken = default);

        // W3 list-scoping overloads: identical to the generated GetListAsync/GetCountAsync but with a leading
        // actorScope. When actorScope is non-null the query is narrowed to ActorId ∈ actorScope (SQL IN, pushed
        // down — no in-memory paging); a null actorScope applies no scope (equivalent to the base overload).
        // actorScope has NO default value so these never collide with the generated overloads at a call site.
        Task<List<PointsOfService>> GetListAsync(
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
            CancellationToken cancellationToken = default);

        Task<long> GetCountAsync(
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
            CancellationToken cancellationToken = default);
    }
}