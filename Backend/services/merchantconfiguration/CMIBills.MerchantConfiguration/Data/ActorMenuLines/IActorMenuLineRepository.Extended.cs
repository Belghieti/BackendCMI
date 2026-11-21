using CMIBills.MerchantConfiguration.Enums;

namespace CMIBills.MerchantConfiguration.ActorMenuLines
{
    public partial interface IActorMenuLineRepository
    {
        // W3 list-scoping ④ overloads: identical to the generated GetListAsync/GetCountAsync but with a leading
        // actorScope. When actorScope is non-null the query is narrowed to ActorId ∈ actorScope (SQL IN, pushed
        // down — no in-memory paging); a null actorScope applies no scope (equivalent to the base overload).
        // actorScope has NO default value so these never collide with the generated overloads at a call site.
        Task<List<ActorMenuLine>> GetListAsync(
            IReadOnlyCollection<Guid>? actorScope,
            string? filterText = null,
            Guid? actorId = null,
            int? menuLineId = null,
            bool? isEnabled = null,
            ActorType? actorType = null,
            Guid? actorTypeId = null,
            string? sorting = null,
            int maxResultCount = int.MaxValue,
            int skipCount = 0,
            CancellationToken cancellationToken = default);

        Task<long> GetCountAsync(
            IReadOnlyCollection<Guid>? actorScope,
            string? filterText = null,
            Guid? actorId = null,
            int? menuLineId = null,
            bool? isEnabled = null,
            ActorType? actorType = null,
            Guid? actorTypeId = null,
            CancellationToken cancellationToken = default);
    }
}
