using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CMIBills.Authentication.POS.Extensions;
using CMIBills.Payment.Data.Authorization;
using Microsoft.Extensions.Logging;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Security.Claims;
using Volo.Abp.Users;

namespace CMIBills.Payment.Services.Authorization
{
    /// <inheritdoc cref="IAccessibleActorScopeResolver"/>
    public class AccessibleActorScopeResolver : IAccessibleActorScopeResolver, ITransientDependency
    {
        private readonly ICurrentUser _currentUser;
        private readonly ICurrentPrincipalAccessor _currentPrincipalAccessor;
        private readonly IActorAccessResolver _actorAccessResolver;
        private readonly IActorHierarchyReadRepository _hierarchyRepository;
        private readonly ILogger<AccessibleActorScopeResolver> _logger;

        public AccessibleActorScopeResolver(
            ICurrentUser currentUser,
            ICurrentPrincipalAccessor currentPrincipalAccessor,
            IActorAccessResolver actorAccessResolver,
            IActorHierarchyReadRepository hierarchyRepository,
            ILogger<AccessibleActorScopeResolver> logger)
        {
            _currentUser = currentUser;
            _currentPrincipalAccessor = currentPrincipalAccessor;
            _actorAccessResolver = actorAccessResolver;
            _hierarchyRepository = hierarchyRepository;
            _logger = logger;
        }

        public async Task<ActorScope> ResolveForCurrentCallerAsync(CancellationToken cancellationToken = default)
        {
            // (1) Super-admin (admin / AdminCMI / superadmin) or CMI read-across (cmiuser) — see everything.
            if (CallerActorClaims.IsSuperAdmin(_currentUser) || CallerActorClaims.IsReadAcross(_currentUser))
            {
                return ActorScope.Unrestricted;
            }

            // (2) Terminal session — scoped to its OWN chain (self + PDV + operator), never a sibling.
            //     ResolveAncestryChainAsync keys on Terminal.Id == ActorId and yields the terminal/pdv/operator triple.
            var terminalRaw = _currentPrincipalAccessor.Principal?.GetTerminalId();
            if (!string.IsNullOrEmpty(terminalRaw) && Guid.TryParse(terminalRaw, out var terminalId))
            {
                var chain = await _actorAccessResolver.ResolveAncestryChainAsync(terminalId, cancellationToken).ConfigureAwait(false);
                if (chain.Count == 0)
                {
                    return ActorScope.Empty;
                }

                // MULTI-MERCHANT (E6/S6.4). A box authenticates on behalf of the merchants standing on it,
                // and their payments are keyed on THEIR terminal id, not on the box's — so without this a
                // multi-merchant box could not read back a payment it had just taken. Resolved per request
                // rather than carried in the token: detaching a merchant must take effect immediately.
                // Empty for a standalone terminal, so the scope is byte-for-byte what it was.
                //
                // ---------------------------------------------------------------------------------
                // ACCEPTED DECISION — the widening is BOX-WIDE, and that is deliberate.
                //
                // Review finding E6-F1 pointed out that this resolver is shared: it drives
                // GetPaymentByReferenceAsync (which S6.4 asks for) AND the ActorPaymentModes and
                // ActorPaymentMethods list endpoints (which it does not). So a host session can also
                // enumerate its merchants' enabled methods, with their fees and limits.
                //
                // That was escalated as a product question — "can the merchants sharing one box be
                // independent businesses, whose commercial terms must not be visible to each other?"
                // The answer is no: a box belongs to a single commercial owner. The widening is
                // therefore ACCEPTED as intended rather than made opt-in, and PRD decision D1
                // (history scoping) is CLOSED as box-wide. See prd-multimerchant-tpe.md §11.
                //
                // What this does NOT license: it is scoped to terminals actually hosted on the
                // caller's box, resolved per request, and empty for a standalone. A future
                // requirement to hide one merchant's terms from another cannot be met by tightening
                // a call site — it needs the separately-permissioned view FR-32 describes, because
                // this method would still be handing out the wider scope.
                // ---------------------------------------------------------------------------------
                var hosted = await _actorAccessResolver
                    .ResolveHostedTerminalIdsAsync(terminalId, cancellationToken).ConfigureAwait(false);

                if (hosted.Count == 0)
                {
                    return ActorScope.ForActors(chain);
                }

                var scoped = new HashSet<Guid>(chain);
                foreach (var hostedTerminalId in hosted)
                {
                    scoped.Add(hostedTerminalId);
                }

                return ActorScope.ForActors(scoped);
            }

            // (3) Backoffice user — their management anchors (own level) PLUS everything below those anchors.
            var anchors = CallerActorClaims.ReadManagementAnchorIds(_currentUser);
            if (anchors.Count == 0)
            {
                _logger.LogDebug("AccessibleActorScopeResolver: caller has no terminal session and no anchors; empty scope.");
                return ActorScope.Empty;
            }

            var accessible = new HashSet<Guid>(anchors);
            foreach (var anchor in anchors)
            {
                await AddDescendantsAsync(anchor, accessible, cancellationToken).ConfigureAwait(false);
            }

            return ActorScope.ForActors(accessible);
        }

        /// <inheritdoc/>
        public async Task<IReadOnlyCollection<Guid>> ResolveBoxTerminalIdsAsync(
            Guid terminalId,
            CancellationToken cancellationToken = default)
        {
            if (terminalId == Guid.Empty)
            {
                // Passed through, not repaired — see the interface remarks.
                return new[] { Guid.Empty };
            }

            var hosted = await _actorAccessResolver
                .ResolveHostedTerminalIdsAsync(terminalId, cancellationToken).ConfigureAwait(false);

            if (hosted.Count == 0)
            {
                // Standalone or Hosted row: the box is the terminal itself. Same single id the history
                // query has always been keyed on, so the whole existing fleet is untouched.
                return new[] { terminalId };
            }

            var box = new HashSet<Guid>(hosted) { terminalId };
            return box.ToList();
        }

        /// <summary>
        /// Downward expansion for a single anchor. The codebase otherwise only ever walks UPWARD (ancestor
        /// claims), so descendants are computed here from the shared hierarchy tables. The two probes are
        /// TYPE-AGNOSTIC by design — a mismatched anchor simply yields nothing:
        ///   * child PDVs — PDV rows whose ParentActorId == anchor (an Operator anchor -> its PDVs).
        ///   * terminals — every terminal whose terminal/pdv/operator chain contains the anchor (Operator ->
        ///     all its terminals; PDV -> its terminals; Terminal -> itself). Terminal Id == ActorId, so the
        ///     returned ids ARE terminal actor ids.
        /// </summary>
        private async Task AddDescendantsAsync(Guid anchor, HashSet<Guid> accessible, CancellationToken cancellationToken)
        {
            var childPdvActorIds = await _hierarchyRepository.GetChildPdvActorIdsByParentAsync(anchor, cancellationToken).ConfigureAwait(false);
            foreach (var pdvActorId in childPdvActorIds)
            {
                accessible.Add(pdvActorId);
            }

            var terminalIds = await _hierarchyRepository.GetTerminalIdsByActorAsync(anchor, cancellationToken).ConfigureAwait(false);
            foreach (var terminalId in terminalIds)
            {
                accessible.Add(terminalId);
            }
        }
    }
}
