using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CMIBills.Payment.ActorPaymentMethods;
using CMIBills.Payment.ActorPaymentModes;
using CMIBills.Payment.Data.Authorization;
using Microsoft.Extensions.Logging;
using Volo.Abp.DependencyInjection;

namespace CMIBills.Payment.Services.Authorization
{
    /// <inheritdoc cref="IActorAccessResolver"/>
    public class ActorAccessResolver : IActorAccessResolver, ITransientDependency
    {
        private readonly IActorHierarchyReadRepository _hierarchyRepository;
        private readonly IActorPaymentModeRepository _actorPaymentModeRepository;
        private readonly IActorPaymentMethodRepository _actorPaymentMethodRepository;
        private readonly ILogger<ActorAccessResolver> _logger;

        public ActorAccessResolver(
            IActorHierarchyReadRepository hierarchyRepository,
            IActorPaymentModeRepository actorPaymentModeRepository,
            IActorPaymentMethodRepository actorPaymentMethodRepository,
            ILogger<ActorAccessResolver> logger)
        {
            _hierarchyRepository = hierarchyRepository;
            _actorPaymentModeRepository = actorPaymentModeRepository;
            _actorPaymentMethodRepository = actorPaymentMethodRepository;
            _logger = logger;
        }

        public async Task<Guid?> ResolveEntityActorIdAsync(ActorEntityKind kind, Guid entityId, CancellationToken cancellationToken = default)
        {
            switch (kind)
            {
                case ActorEntityKind.ActorPaymentMode:
                    return (await _actorPaymentModeRepository.FindAsync(entityId, cancellationToken: cancellationToken).ConfigureAwait(false))?.ActorId;

                case ActorEntityKind.ActorPaymentMethod:
                    return (await _actorPaymentMethodRepository.FindAsync(entityId, cancellationToken: cancellationToken).ConfigureAwait(false))?.ActorId;

                default:
                    return null;
            }
        }

        public async Task<IReadOnlyCollection<Guid>> ResolveHostedTerminalIdsAsync(Guid hostTerminalId, CancellationToken cancellationToken = default)
        {
            if (hostTerminalId == Guid.Empty)
            {
                return Array.Empty<Guid>();
            }

            return await _hierarchyRepository.GetHostedTerminalIdsAsync(hostTerminalId, cancellationToken).ConfigureAwait(false);
        }

        public async Task<IReadOnlyCollection<Guid>> ResolveAncestryChainAsync(Guid actorId, CancellationToken cancellationToken = default)
        {
            if (actorId == Guid.Empty)
            {
                return Array.Empty<Guid>();
            }

            // (1) TERMINAL? The Terminals projection keys on Id == ActorId for terminals; a hit yields the
            //     full terminal->pdv->operator triple in one indexed read.
            var terminal = await _hierarchyRepository.GetTerminalHierarchyAsync(actorId, cancellationToken).ConfigureAwait(false);
            if (terminal.TerminalActorId != null)
            {
                var chain = new List<Guid> { terminal.TerminalActorId.Value };
                if (terminal.PdvActorId.HasValue) chain.Add(terminal.PdvActorId.Value);
                if (terminal.OperatorActorId.HasValue) chain.Add(terminal.OperatorActorId.Value);
                return chain;
            }

            // (2) PDV? Found by its ActorId; its ParentActorId is the owning Operator.
            var pdv = await _hierarchyRepository.GetPdvAncestryByActorIdAsync(actorId, cancellationToken).ConfigureAwait(false);
            if (pdv != null)
            {
                var chain = new List<Guid> { actorId };
                if (pdv.ParentActorId.HasValue) chain.Add(pdv.ParentActorId.Value);
                return chain;
            }

            // (3) OPERATOR (or unrecognised) — a hierarchy root; only itself grants access.
            //     If the id is genuinely unknown this still yields {actorId}, which simply won't intersect
            //     any caller's anchors -> deny, the safe outcome.
            _logger.LogDebug("ActorAccessResolver: {ActorId} not a terminal or PDV; treating as operator/root.", actorId);
            return new List<Guid> { actorId };
        }
    }
}
