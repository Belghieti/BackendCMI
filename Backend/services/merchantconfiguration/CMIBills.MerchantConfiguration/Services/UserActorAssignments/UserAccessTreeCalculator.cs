using CMIBills.MerchantConfiguration.Actors;
using CMIBills.MerchantConfiguration.Enums;
using CMIBills.MerchantConfiguration.Grpc.InBound.Services;
using CMIBills.MerchantConfiguration.PointsOfServices;
using CMIBills.MerchantConfiguration.Services.Dtos.UserActorAssignments;
using CMIBills.MerchantConfiguration.UserActorAssignments;
using Volo.Abp;
using Volo.Abp.Application.Services;

namespace CMIBills.MerchantConfiguration.Services.UserActorAssignments
{
    [RemoteService(isEnabled: false)]
    public class UserAccessTreeCalculator : ApplicationService, IUserAccessTreeCalculator
    {
        private readonly IUserActorAssignmentRepository _assignRepo;
        private readonly IPointsOfServiceRepository _pdvRepo;
        private readonly POSAuthenticationService _posService;
        private readonly IActorRepository _actorRepo;

        public UserAccessTreeCalculator(
            IUserActorAssignmentRepository assignRepo,
            IPointsOfServiceRepository pdvRepo,
            POSAuthenticationService posService,
            IActorRepository actorRepo)
        {
            _assignRepo = assignRepo;
            _pdvRepo = pdvRepo;
            _posService = posService;
            _actorRepo = actorRepo;
        }

        public async Task<UserAccessCacheDto> CalculateAsync(Guid userId, bool includeInactive)
        {
            var result = new UserAccessCacheDto
            {
                UserId = userId,
                CalculatedAt = DateTime.UtcNow
            };

            var assignments = await _assignRepo.GetByUserIdAsync(userId, onlyActive: true);

            // 1. Collect all related IDs through the hierarchy
            var op = new HashSet<Guid>();
            var pdv = new HashSet<Guid>();
            var term = new HashSet<Guid>();
            var pdvEntities = new List<PointsOfService>();

            foreach (var a in assignments)
            {
                if (a.AssignedActorType == ActorType.Operator)
                    op.Add(a.ActorId);

                else if (a.AssignedActorType == ActorType.PDV)
                {
                    pdv.Add(a.ActorId);
                    await ResolvePDVParentAsync(a.ActorId, op, pdvEntities);
                }

                else if (a.AssignedActorType == ActorType.Terminal)
                {
                    term.Add(a.ActorId);
                    await ResolveTerminalParentsAsync(a.ActorId, pdv, op, pdvEntities);
                }
            }

            // 2. Fetch all Actor Entities from DB in one go
            var allIds = op.Union(pdv).Union(term).Distinct().ToList();
            var actors = await _actorRepo.GetListByIdsAsync(allIds);

            if (!includeInactive)
                actors = actors.Where(a => a.IsActive).ToList();

            // 3. Filter the ID HashSets to ensure we only have valid/active ones
            var validActorIds = actors.Select(a => a.Id).ToHashSet();

            op.RemoveWhere(x => !validActorIds.Contains(x));
            pdv.RemoveWhere(x => !validActorIds.Contains(x));
            term.RemoveWhere(x => !validActorIds.Contains(x));

            // 4. Create a Lookup Dictionary for Codes (Id -> Code)
            // Assumes 'Actor' entity has a 'Code' property
            var codeMap = actors.ToDictionary(k => k.Id, v => v.Code);

            // 5. Define the Func to get codes for a list of IDs
            Func<IEnumerable<Guid>, List<string>> getCodesForIds = (ids) =>
            {
                return ids.Select(id => codeMap.TryGetValue(id, out var code) ? code : null)
                          .Where(code => !string.IsNullOrWhiteSpace(code))
                          .ToList();
            };

            // 6. Fill the Result
            if (assignments.Any())
            {
                result.AssignedActorType = assignments.First().AssignedActorType;
            }

            // Map IDs
            result.OperatorIds = op.ToList();
            result.PdvIds = pdv.ToList();
            result.TerminalIds = term.ToList();

            // Map Codes using the Func
            result.OperatorCodes = getCodesForIds(op);
            result.PdvCodes = getCodesForIds(pdv);
            result.TerminalCodes = getCodesForIds(term);

            // TTL calc
            var (accTtl, refTtl) = CalculateTtls(pdvEntities);
            result.AccessTokenTtlMinutes = accTtl;
            result.RefreshTokenTtlMinutes = refTtl;

            return result;
        }

        private (int acc, int refTtl) CalculateTtls(List<PointsOfService> pdvs)
        {
            if (pdvs.Count == 0)
                return (UserActorAssignmentConsts.DEFAULT_ACCESS_TOKEN_TTL_MINUTES, UserActorAssignmentConsts.DEFAULT_REFRESH_TOKEN_TTL_MINUTES);

            var acc = pdvs.Where(p => p.AccessTokenTtlMinutes.HasValue)
                          .Select(p => p.AccessTokenTtlMinutes.Value)
                          .DefaultIfEmpty(UserActorAssignmentConsts.DEFAULT_ACCESS_TOKEN_TTL_MINUTES)
                          .Min();

            var refresh = pdvs.Where(p => p.RefreshTokenTtlMinutes.HasValue)
                              .Select(p => p.RefreshTokenTtlMinutes.Value)
                              .DefaultIfEmpty(UserActorAssignmentConsts.DEFAULT_REFRESH_TOKEN_TTL_MINUTES)
                              .Min();

            return (acc, refresh);
        }

        private async Task ResolvePDVParentAsync(Guid pdvId, HashSet<Guid> op, List<PointsOfService> list)
        {
            var pdv = await _pdvRepo.GetByActorIdAsync(pdvId);
            if (pdv == null) return;

            list.Add(pdv);
            if (pdv.ParentActorId.HasValue)
                op.Add(pdv.ParentActorId.Value);
        }

        private async Task ResolveTerminalParentsAsync(
            Guid terminalId, HashSet<Guid> pdv, HashSet<Guid> op, List<PointsOfService> list)
        {
            var t = await _posService.GetTerminalByIdAsync(terminalId);
            if (t == null) return;

            if (Guid.TryParse(t.PdvId, out var pdvId))
            {
                pdv.Add(pdvId);
                await ResolvePDVParentAsync(pdvId, op, list);
            }
        }
    }

}
