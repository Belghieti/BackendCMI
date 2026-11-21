using System;
using System.Threading.Tasks;
using CMIBills.Payment.Enums.Actors;
using CMIBills.Payment.Enums.Authorization;

namespace CMIBills.Payment.Services.Authorization
{
    /// <summary>
    /// Resolves the data-driven authentication requirement for a payment mode across the actor
    /// hierarchy (Terminal → PDV → Operator, nearest explicit wins) — identical to how payment-mode
    /// enablement is resolved. Backed by a per-actor Redis cache (60s TTL). Returns null when no
    /// actor in the chain configures a requirement, in which case the enforcer falls back to the
    /// legacy clientType rules.
    /// </summary>
    public interface IAuthRequirementResolver
    {
        Task<PaymentAuthRequirement?> ResolveAsync(
            ActorType startType,
            Guid? terminalActorId,
            Guid? pdvActorId,
            Guid? operatorActorId,
            string modeCode);

        /// <summary>
        /// Invalidate the cached explicit requirement(s) for a given actor across all known payment
        /// modes. Called on backoffice writes to an ActorPaymentMode row. Because the cache grain is
        /// per-actor (matching the write grain), this is an exact invalidation — a change at any level
        /// (Terminal/PDV/Operator) is reflected immediately for every chain that passes through it.
        /// </summary>
        Task InvalidateAsync(Guid actorId);
    }
}
