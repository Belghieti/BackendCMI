using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CMIBills.Authentication.POS.Extensions;
using CMIBills.MerchantConfiguration.Data.Terminals;
using CMIBills.MerchantConfiguration.PointsOfServices;
using Microsoft.Extensions.Logging;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Security.Claims;
using Volo.Abp.Users;

namespace CMIBills.MerchantConfiguration.Services.Authorization
{
    /// <inheritdoc cref="IAccessibleActorScopeResolver"/>
    public class AccessibleActorScopeResolver : IAccessibleActorScopeResolver, ITransientDependency
    {
        private readonly ICurrentUser _currentUser;
        private readonly ICurrentPrincipalAccessor _currentPrincipalAccessor;
        private readonly IActorAccessResolver _actorAccessResolver;
        private readonly IPointsOfServiceRepository _pointsOfServiceRepository;
        private readonly ITerminalActorHierarchyRepository _terminalHierarchyRepository;
        private readonly ILogger<AccessibleActorScopeResolver> _logger;

        public AccessibleActorScopeResolver(
            ICurrentUser currentUser,
            ICurrentPrincipalAccessor currentPrincipalAccessor,
            IActorAccessResolver actorAccessResolver,
            IPointsOfServiceRepository pointsOfServiceRepository,
            ITerminalActorHierarchyRepository terminalHierarchyRepository,
            ILogger<AccessibleActorScopeResolver> logger)
        {
            _currentUser = currentUser;
            _currentPrincipalAccessor = currentPrincipalAccessor;
            _actorAccessResolver = actorAccessResolver;
            _pointsOfServiceRepository = pointsOfServiceRepository;
            _terminalHierarchyRepository = terminalHierarchyRepository;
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
                return chain.Count == 0 ? ActorScope.Empty : ActorScope.ForActors(chain);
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

        /// <summary>
        /// Downward expansion for a single anchor. The codebase otherwise only ever walks UPWARD
        /// (UserAccessTreeCalculator builds ancestor claims), so descendants are computed here from the local
        /// hierarchy tables. The two probes are TYPE-AGNOSTIC by design — a mismatched anchor simply yields
        /// nothing — so no per-anchor type hint is needed:
        ///   * child PDVs — <see cref="IPointsOfServiceRepository.GetListByParentActorIdAsync"/>: PDV rows whose
        ///     ParentActorId == anchor (an Operator anchor → its PDVs; a PDV/Terminal anchor → none).
        ///   * terminals — <see cref="ITerminalActorHierarchyRepository.GetTerminalIdsByActorAsync"/>: every terminal
        ///     whose terminal/pdv/operator chain contains the anchor (Operator → all its terminals across all its
        ///     PDVs; PDV → its terminals; Terminal → itself). Terminal Id == ActorId here, so the returned ids ARE
        ///     terminal actor ids.
        /// Billers are intentionally NOT expanded: PointsOfServices needs only PDVs + terminals + self, and billers
        /// link to operators through the many-to-many OPERATOR_BILLER relation (not the actor hierarchy) — that
        /// branch is added when the Billers resource is scoped.
        /// </summary>
        private async Task AddDescendantsAsync(Guid anchor, HashSet<Guid> accessible, CancellationToken cancellationToken)
        {
            var childPdvs = await _pointsOfServiceRepository.GetListByParentActorIdAsync(anchor, cancellationToken).ConfigureAwait(false);
            foreach (var pdv in childPdvs)
            {
                accessible.Add(pdv.ActorId);
            }

            var terminalIds = await _terminalHierarchyRepository.GetTerminalIdsByActorAsync(anchor, cancellationToken).ConfigureAwait(false);
            foreach (var terminalId in terminalIds)
            {
                accessible.Add(terminalId);
            }
        }
    }
}
