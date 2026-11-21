using System.Threading;
using System.Threading.Tasks;

namespace CMIBills.MerchantConfiguration.Services.Authorization
{
    /// <summary>
    /// Resolves, for the CURRENT HTTP caller, the set of actor ids they may see when LISTING or READING an
    /// actor-scoped resource — the list-side counterpart to the per-item <see cref="RequireActorAccessAttribute"/>.
    /// Resource-agnostic: it returns actor ids only; each app-service applies them against its own actor key.
    ///
    /// Policy (W3):
    ///   - super-admin (admin / AdminCMI / superadmin) or read-across (cmiuser) ⇒ <see cref="ActorScope.Unrestricted"/>;
    ///   - terminal session (terminal_id claim) ⇒ its OWN chain (self + PDV + operator), never a sibling;
    ///   - backoffice user ⇒ their management anchors PLUS every descendant of those anchors;
    ///   - authenticated but anchorless / no context ⇒ <see cref="ActorScope.Empty"/> (query yields nothing).
    /// </summary>
    public interface IAccessibleActorScopeResolver
    {
        Task<ActorScope> ResolveForCurrentCallerAsync(CancellationToken cancellationToken = default);
    }
}
