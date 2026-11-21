using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CMIBills.MerchantConfiguration.ActorMenuLines;
using CMIBills.MerchantConfiguration.Billers;
using CMIBills.MerchantConfiguration.Bills;
using CMIBills.MerchantConfiguration.Data.Terminals;
using CMIBills.MerchantConfiguration.Operators;
using CMIBills.MerchantConfiguration.PointsOfServices;
using CMIBills.MerchantConfiguration.UserActorAssignments;
using Microsoft.Extensions.Logging;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;

namespace CMIBills.MerchantConfiguration.Services.Authorization
{
    /// <inheritdoc cref="IActorAccessResolver"/>
    public class ActorAccessResolver : IActorAccessResolver, ITransientDependency
    {
        private readonly ITerminalActorHierarchyRepository _terminalHierarchyRepository;
        private readonly IPointsOfServiceRepository _pointsOfServiceRepository;
        private readonly IOperatorRepository _operatorRepository;
        private readonly IBillerRepository _billerRepository;
        private readonly IBillRepository _billRepository;
        private readonly IActorMenuLineRepository _actorMenuLineRepository;
        private readonly IUserActorAssignmentRepository _userActorAssignmentRepository;
        private readonly ILogger<ActorAccessResolver> _logger;

        public ActorAccessResolver(
            ITerminalActorHierarchyRepository terminalHierarchyRepository,
            IPointsOfServiceRepository pointsOfServiceRepository,
            IOperatorRepository operatorRepository,
            IBillerRepository billerRepository,
            IBillRepository billRepository,
            IActorMenuLineRepository actorMenuLineRepository,
            IUserActorAssignmentRepository userActorAssignmentRepository,
            ILogger<ActorAccessResolver> logger)
        {
            _terminalHierarchyRepository = terminalHierarchyRepository;
            _pointsOfServiceRepository = pointsOfServiceRepository;
            _operatorRepository = operatorRepository;
            _billerRepository = billerRepository;
            _billRepository = billRepository;
            _actorMenuLineRepository = actorMenuLineRepository;
            _userActorAssignmentRepository = userActorAssignmentRepository;
            _logger = logger;
        }

        public async Task<Guid?> ResolveEntityActorIdAsync(ActorEntityKind kind, Guid entityId, CancellationToken cancellationToken = default)
        {
            switch (kind)
            {
                case ActorEntityKind.Operator:
                    return (await _operatorRepository.FindAsync(entityId, cancellationToken: cancellationToken).ConfigureAwait(false))?.ActorId;

                case ActorEntityKind.Pdv:
                    return (await _pointsOfServiceRepository.FindAsync(entityId, cancellationToken: cancellationToken).ConfigureAwait(false))?.ActorId;

                case ActorEntityKind.Biller:
                    return (await _billerRepository.FindAsync(entityId, cancellationToken: cancellationToken).ConfigureAwait(false))?.ActorId;

                case ActorEntityKind.Bill:
                    // Two hops: Bill.BillerId -> Biller.ActorId.
                    var bill = await _billRepository.FindAsync(entityId, cancellationToken: cancellationToken).ConfigureAwait(false);
                    if (bill == null) return null;
                    return (await _billerRepository.FindAsync(bill.BillerId, cancellationToken: cancellationToken).ConfigureAwait(false))?.ActorId;

                case ActorEntityKind.ActorMenuLine:
                    // Single hop: the override row carries its own ActorId directly.
                    return (await _actorMenuLineRepository.FindAsync(entityId, cancellationToken: cancellationToken).ConfigureAwait(false))?.ActorId;

                case ActorEntityKind.UserActorAssignment:
                    // Single hop: the assignment's ActorId is the anchor being granted (NOT UserId).
                    return (await _userActorAssignmentRepository.FindAsync(entityId, cancellationToken: cancellationToken).ConfigureAwait(false))?.ActorId;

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

            // Not cached, and deliberately so: attaching or detaching a merchant has to change what the
            // box may reach on the very next request, which is the whole point of resolving at check time.
            return await _terminalHierarchyRepository
                .GetHostedTerminalIdsAsync(hostTerminalId, cancellationToken).ConfigureAwait(false);
        }

        public async Task<IReadOnlyCollection<Guid>> ResolveAncestryChainAsync(Guid actorId, CancellationToken cancellationToken = default)
        {
            if (actorId == Guid.Empty)
            {
                return Array.Empty<Guid>();
            }

            // (1) TERMINAL? The Terminals projection keys on Id == ActorId for terminals; a hit yields the
            //     full terminal→pdv→operator triple in one indexed read.
            var terminal = await _terminalHierarchyRepository.GetHierarchyAsync(actorId, cancellationToken).ConfigureAwait(false);
            if (terminal?.TerminalActorId != null)
            {
                var chain = new List<Guid> { terminal.TerminalActorId.Value };
                if (terminal.PdvActorId.HasValue) chain.Add(terminal.PdvActorId.Value);
                if (terminal.OperatorActorId.HasValue) chain.Add(terminal.OperatorActorId.Value);
                return chain;
            }

            // (2) PDV? Found by its ActorId; its ParentActorId is the owning Operator.
            var pdv = await _pointsOfServiceRepository.GetByActorIdAsync(actorId).ConfigureAwait(false);
            if (pdv != null)
            {
                var chain = new List<Guid> { actorId };
                if (pdv.ParentActorId.HasValue) chain.Add(pdv.ParentActorId.Value);
                return chain;
            }

            // (2b) BILLER? A biller's owning Operator(s) are linked through the OPERATOR_BILLER ActorRelation
            //      (relation table + relation-type code) — NOT a ParentActorId FK, and it's many-to-many. This
            //      mirrors exactly how GetBillsByOperatorAsync walks operator↔biller. Without the correct hop the
            //      Biller gate denies every non-super-admin caller even for a biller legitimately under their
            //      operator (bug caught by the W2 test agent; wrong ParentActorId hop corrected here).
            var biller = await _billerRepository.FirstOrDefaultAsync(b => b.ActorId == actorId).ConfigureAwait(false);
            if (biller != null)
            {
                var chain = new List<Guid> { actorId };
                var operatorActorIds = await _billerRepository.GetOperatorActorIdsByBillerAsync(actorId).ConfigureAwait(false);
                chain.AddRange(operatorActorIds);
                return chain;
            }

            // (3) OPERATOR (or unrecognised) — a hierarchy root; only itself grants access.
            //     If the id is genuinely unknown this still yields {actorId}, which simply won't intersect
            //     any caller's anchors → deny, the safe outcome.
            _logger.LogDebug("ActorAccessResolver: {ActorId} not a terminal or PDV; treating as operator/root.", actorId);
            return new List<Guid> { actorId };
        }
    }
}
