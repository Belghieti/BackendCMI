using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace CMIBills.Payment.Services.Authorization
{
    /// <summary>
    /// Resolves, for the CURRENT HTTP caller, the set of actor ids they may see when LISTING or READING an
    /// actor-scoped resource — the list-side counterpart to the per-item <see cref="RequireActorAccessAttribute"/>.
    /// Resource-agnostic: it returns actor ids only; each app-service applies them against its own actor key.
    ///
    /// Policy (matches MerchantConfiguration W3):
    ///   - super-admin (admin / AdminCMI / superadmin) or read-across (cmiuser) ⇒ <see cref="ActorScope.Unrestricted"/>;
    ///   - terminal session (terminal_id claim) ⇒ its OWN chain (self + PDV + operator), never a sibling;
    ///   - backoffice user ⇒ their management anchors PLUS every descendant of those anchors;
    ///   - authenticated but anchorless / no context ⇒ <see cref="ActorScope.Empty"/> (query yields nothing).
    /// </summary>
    public interface IAccessibleActorScopeResolver
    {
        Task<ActorScope> ResolveForCurrentCallerAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// MULTI-MERCHANT (E8/S8.1, decision D1). The whole BOX behind one terminal id: that terminal
        /// plus every merchant standing on it. Exactly <c>{ terminalId }</c> for a Standalone or Hosted
        /// row — which is the entire fleet today — so a caller that is not a box sees byte-for-byte what
        /// it saw before.
        ///
        /// <para>
        /// Deliberately NOT <see cref="ResolveForCurrentCallerAsync"/>. That one answers "what may this
        /// HTTP caller see anywhere in the system": it short-circuits to
        /// <see cref="ActorScope.Unrestricted"/> for an admin and it carries PDV and Operator ids as well
        /// as terminal ids. Payment history has always been keyed on the terminal the session names and
        /// on nothing else; widening it to the caller's whole scope would turn an admin's terminal
        /// history into the entire payments table. This method widens the KEY by one derived hop and
        /// changes nothing else.
        /// </para>
        ///
        /// <para>
        /// Resolved per request from the parent link, never from the token: no token ever names a hosted
        /// terminal, so detaching a merchant closes the box's view of its payments on the very next call.
        /// </para>
        ///
        /// <para>
        /// <c>Guid.Empty</c> in, <c>{ Guid.Empty }</c> out — still, deliberately. The all-zeros terminal
        /// claim was an escape hatch on the history query (the repository skips its terminal predicate on
        /// <c>Guid.Empty</c>, so the page became the whole table); D9 closed it at the ENDPOINT, where the
        /// claim is read and where an unusable session can be answered with an authorization error. This
        /// helper still passes it through rather than quietly repairing it, because a scoping helper that
        /// silently rewrites its input hides exactly the kind of bug D9 was.
        /// </para>
        /// </summary>
        Task<IReadOnlyCollection<Guid>> ResolveBoxTerminalIdsAsync(Guid terminalId, CancellationToken cancellationToken = default);
    }
}
