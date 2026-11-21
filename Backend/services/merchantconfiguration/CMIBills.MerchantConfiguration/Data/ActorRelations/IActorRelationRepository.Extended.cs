namespace CMIBills.MerchantConfiguration.ActorRelations
{
    public partial interface IActorRelationRepository
    {
        Task<bool> VerifyTerminalBelongsToAllPdvsAsync(
            string terminalCode,
            IReadOnlyList<string> pdvCodes,
            CancellationToken cancellationToken = default);

        Task<bool> VerifyTerminalBelongsToPdvAsync(
            string terminalCode,
            string pdvCode,
            CancellationToken cancellationToken = default);

        // W3 list-scoping ④ overloads: identical to the generated GetListAsync/GetCountAsync but with a leading
        // actorScope. An ActorRelation is TWO-SIDED, so a non-null actorScope narrows to
        // (FromActorId ∈ actorScope) OR (ToActorId ∈ actorScope) — a relation is visible if EITHER endpoint is
        // in the caller's scope. A null actorScope applies no scope (equivalent to the base overload).
        // actorScope has NO default value so these never collide with the generated overloads at a call site.
        Task<List<ActorRelation>> GetListAsync(
            IReadOnlyCollection<Guid>? actorScope,
            string? filterText = null,
            Guid? fromActorId = null,
            Guid? toActorId = null,
            Guid? relationTypeId = null,
            bool? isActive = null,
            DateTime? validFromMin = null,
            DateTime? validFromMax = null,
            DateTime? validUntilMin = null,
            DateTime? validUntilMax = null,
            string? sorting = null,
            int maxResultCount = int.MaxValue,
            int skipCount = 0,
            CancellationToken cancellationToken = default);

        Task<long> GetCountAsync(
            IReadOnlyCollection<Guid>? actorScope,
            string? filterText = null,
            Guid? fromActorId = null,
            Guid? toActorId = null,
            Guid? relationTypeId = null,
            bool? isActive = null,
            DateTime? validFromMin = null,
            DateTime? validFromMax = null,
            DateTime? validUntilMin = null,
            DateTime? validUntilMax = null,
            CancellationToken cancellationToken = default);
    }
}