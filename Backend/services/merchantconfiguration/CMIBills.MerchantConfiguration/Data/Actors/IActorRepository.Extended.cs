namespace CMIBills.MerchantConfiguration.Actors
{
    public partial interface IActorRepository
    {
        Task<List<Actor>> GetListByIdsAsync(
            List<Guid> actorIds,
            string? filterText = null,
            string? name = null,
            string? code = null,
            string? description = null,
            bool? isActive = null,
            Guid? actorTypeId = null,
            string? sorting = null,
            int maxResultCount = int.MaxValue,
            int skipCount = 0,
            CancellationToken cancellationToken = default);

        Task<long> GetCountByIdsAsync(
            List<Guid> actorIds,
            string? filterText = null,
            string? name = null,
            string? code = null,
            string? description = null,
            bool? isActive = null,
            Guid? actorTypeId = null,
            CancellationToken cancellationToken = default);
    }
}