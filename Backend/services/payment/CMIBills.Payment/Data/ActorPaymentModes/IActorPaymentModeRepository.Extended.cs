using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CMIBills.Payment.Enums.Actors;
using CMIBills.Payment.Enums.Authorization;
using CMIBills.Payment.PaymentModes;

namespace CMIBills.Payment.ActorPaymentModes
{
    public partial interface IActorPaymentModeRepository
    {
        // W4 actor-scoping overloads (MANAGEMENT list/count). A null actorScope leaves the query unscoped
        // (WhereIf skips it); a concrete set narrows rows to ActorId ∈ actorScope, pushed down as SQL IN so
        // paging/sorting still happen in the database. Mirrors MerchantConfiguration's PointsOfService pattern.
        Task<List<ActorPaymentMode>> GetListAsync(
            IReadOnlyCollection<Guid>? actorScope,
            string? filterText = null,
            Guid? actorId = null,
            int? paymentModeIdMin = null,
            int? paymentModeIdMax = null,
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
            int? paymentModeIdMin = null,
            int? paymentModeIdMax = null,
            bool? isEnabled = null,
            ActorType? actorType = null,
            Guid? actorTypeId = null,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Returns the EXPLICIT authentication requirement configured on a single actor's enabled
        /// ActorPaymentMode row for the given mode. Null when that actor has no enabled row for the
        /// mode, or the row leaves AuthRequirement unset (inherit). The hierarchical Terminal → PDV →
        /// Operator "nearest wins" walk is done by the resolver (per-actor cached), so this stays a
        /// single-actor lookup that maps 1:1 to the cache/invalidation grain.
        /// </summary>
        Task<PaymentAuthRequirement?> FindExplicitAuthRequirementAsync(string code, Guid actorId);

        /// <summary>
        /// Retrieves active PaymentModes following the hierarchy starting from <paramref name="startType"/>.
        /// Hierarchy: Terminal -> PDV -> Operator.
        /// Returns the configuration of the first level that has enabled modes.
        /// </summary>
        Task<List<PaymentMode>> GetActiveModesByActorAsync(
            ActorType startType,
            Guid? terminalId,
            Guid? pdvId,
            Guid? operatorId);

        /// <summary>
        /// Finds a specific PaymentMode by code following the hierarchy.
        /// Checks if the mode is enabled at the specific level, falling back to parents if the level has no configuration.
        /// </summary>
        Task<PaymentMode?> FindModeByCodeAndActorAsync(
            string code,
            ActorType startType,
            Guid? terminalId,
            Guid? pdvId,
            Guid? operatorId);

    }
}