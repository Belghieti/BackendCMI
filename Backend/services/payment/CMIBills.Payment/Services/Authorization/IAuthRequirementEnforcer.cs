using System;
using System.Threading.Tasks;
using CMIBills.Payment.Enums.Actors;

namespace CMIBills.Payment.Services.Authorization
{
    /// <summary>
    /// App-layer gate that enforces the data-driven (PDV × mode) authentication requirement.
    /// Called by each payment flow AFTER the actor hierarchy (from the request body, via gRPC) and
    /// the mode are resolved — so it never depends on claims to know WHICH requirement applies.
    /// Claims are consulted only to verify the required identities, and only when the resolved
    /// requirement is not None. Throws a non-leaky authorization exception when unsatisfied.
    /// The hierarchy args must match those passed to FindModeByCodeAndActorAsync in the same flow.
    /// </summary>
    public interface IAuthRequirementEnforcer
    {
        /// <param name="hostTerminalActorId">
        /// MULTI-MERCHANT (E6/S6.1). The box <paramref name="terminalActorId"/> stands on, when the named
        /// terminal is HOSTED; null for a standalone terminal, which is every terminal today and therefore
        /// the unchanged path. The session↔terminal binding below refuses a body terminal that is not the
        /// authenticated one; on a multi-merchant box the token names the BOX and the body names a merchant
        /// standing on it, so this is how the binding is told the two ids are legitimately related. It is
        /// passed IN rather than looked up here on purpose: the caller has already fetched the terminal row
        /// over gRPC, and an enforcer that went and re-resolved the hierarchy could reach a different answer
        /// from the one the flow is acting on.
        /// </param>
        Task EnsureSatisfiedAsync(
            ActorType startType,
            Guid? terminalActorId,
            Guid? pdvActorId,
            Guid? operatorActorId,
            string modeCode,
            Guid? hostTerminalActorId = null);
    }
}
