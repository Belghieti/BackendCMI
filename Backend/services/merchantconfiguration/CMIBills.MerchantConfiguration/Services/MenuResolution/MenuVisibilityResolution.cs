using System;
using System.Collections.Generic;

namespace CMIBills.MerchantConfiguration.Services.MenuResolution
{
    /// <summary>
    /// Pure (side-effect free) per-line nearest-explicit-wins resolution over the
    /// Terminal → PDV → Operator actor chain, mirroring the payment-mode / auth-requirement
    /// resolution grain used by the Payment service (see AuthRequirementResolver).
    ///
    /// Semantics (see task spec):
    ///  - Each MenuLine is resolved INDEPENDENTLY (per-key nearest-wins). A row that only overrides
    ///    line A at the terminal level must NOT suppress unrelated line B.
    ///  - Opt-out default: if no ActorMenuLine row exists anywhere in the chain for a line, the line
    ///    is VISIBLE. Hiding requires an explicit IsEnabled=false row at some level, inherited downward.
    ///  - The nearest actor in the chain that has an EXPLICIT row for the line wins (terminal beats PDV,
    ///    PDV beats operator).
    ///
    /// This class holds no infrastructure dependencies so it can be unit-tested directly.
    /// </summary>
    public static class MenuVisibilityResolution
    {
        /// <summary>
        /// Resolve visibility for each requested <paramref name="menuLineIds"/>.
        /// </summary>
        /// <param name="chain">
        /// The actor chain ordered nearest-first: [terminalActorId, pdvActorId, operatorActorId].
        /// Null/absent levels should simply be omitted by the caller.
        /// </param>
        /// <param name="explicitOverridesByActor">
        /// For each actor that has any ActorMenuLine rows: a map MenuLineId -> IsEnabled containing ONLY
        /// the explicit rows stored for that actor (the sparse override table).
        /// </param>
        /// <param name="menuLineIds">The set of MenuLine ids to resolve.</param>
        /// <returns>Map MenuLineId -> visible.</returns>
        public static Dictionary<int, bool> Resolve(
            IReadOnlyList<Guid> chain,
            IReadOnlyDictionary<Guid, IReadOnlyDictionary<int, bool>> explicitOverridesByActor,
            IEnumerable<int> menuLineIds)
        {
            var result = new Dictionary<int, bool>();

            foreach (var lineId in menuLineIds)
            {
                if (result.ContainsKey(lineId))
                {
                    continue;
                }

                // Opt-out default: visible unless an explicit row hides it somewhere in the chain.
                var visible = true;

                foreach (var actorId in chain)
                {
                    if (explicitOverridesByActor.TryGetValue(actorId, out var overrides) &&
                        overrides.TryGetValue(lineId, out var isEnabled))
                    {
                        // Nearest explicit row wins; stop walking further up the chain for THIS line.
                        visible = isEnabled;
                        break;
                    }
                }

                result[lineId] = visible;
            }

            return result;
        }
    }
}
