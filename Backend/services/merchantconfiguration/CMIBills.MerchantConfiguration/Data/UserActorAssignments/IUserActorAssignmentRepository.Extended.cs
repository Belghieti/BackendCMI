using CMIBills.MerchantConfiguration.Enums;

namespace CMIBills.MerchantConfiguration.UserActorAssignments
{
    public partial interface IUserActorAssignmentRepository
    {
        Task<List<UserActorAssignment>> GetByUserIdAsync(
            Guid userId,
            bool onlyActive = true,
            CancellationToken cancellationToken = default);

        Task<UserActorAssignment> FindByUserAndActorAsync(
            Guid userId,
            Guid actorId,
            CancellationToken cancellationToken = default);

        Task<bool> HasAssignmentAsync(
            Guid userId,
            Guid actorId,
            CancellationToken cancellationToken = default);

        // W3 list-scoping ④ overloads: identical to the generated GetListAsync/GetCountAsync but with a leading
        // actorScope. When actorScope is non-null the query is narrowed to ActorId ∈ actorScope (SQL IN, pushed
        // down — no in-memory paging); a null actorScope applies no scope (equivalent to the base overload).
        // actorScope has NO default value so these never collide with the generated overloads at a call site.
        Task<List<UserActorAssignment>> GetListAsync(
            IReadOnlyCollection<Guid>? actorScope,
            string? filterText = null,
            Guid? userId = null,
            Guid? actorId = null,
            ActorType? assignedActorType = null,
            bool? isActive = null,
            Guid? assignedBy = null,
            DateTime? expiresAtMin = null,
            DateTime? expiresAtMax = null,
            string? reason = null,
            string? sorting = null,
            int maxResultCount = int.MaxValue,
            int skipCount = 0,
            CancellationToken cancellationToken = default);

        Task<long> GetCountAsync(
            IReadOnlyCollection<Guid>? actorScope,
            string? filterText = null,
            Guid? userId = null,
            Guid? actorId = null,
            ActorType? assignedActorType = null,
            bool? isActive = null,
            Guid? assignedBy = null,
            DateTime? expiresAtMin = null,
            DateTime? expiresAtMax = null,
            string? reason = null,
            CancellationToken cancellationToken = default);
    }
}