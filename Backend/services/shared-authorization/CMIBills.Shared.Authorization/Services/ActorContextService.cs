using CMIBills.Shared.Authorization.Dtos;
using CMIBills.Shared.Authorization.Enums;
using CMIBills.Shared.Authorization.Interfaces.ActorContexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Users;

namespace CMIBills.Shared.Authorization.Services
{
    public class ActorContextService : IActorContextService, ITransientDependency
    {
        private readonly ICurrentUser _currentUser;
        private readonly ILogger<ActorContextService> _logger;
        private ActorContext _cachedContext;

        public ActorContextService(
            ICurrentUser currentUser,
            ILogger<ActorContextService> logger)
        {
            _currentUser = currentUser;
            _logger = logger;
        }

        public ActorContext GetCurrentActorContext()
        {
            // Cache context for the lifetime of the request
            if (_cachedContext != null)
                return _cachedContext;

            if (!_currentUser.IsAuthenticated)
            {
                _cachedContext = new ActorContext
                {
                    OperatorIds = new List<Guid>(),
                    PdvIds = new List<Guid>(),
                    TerminalIds = new List<Guid>(),
                    Roles = new List<string>()
                };
                return _cachedContext;
            }

            var context = new ActorContext
            {
                UserId = _currentUser.Id ?? Guid.Empty
            };

            // Check if user is super admin based on roles
            var roles = _currentUser.Roles ?? Array.Empty<string>();
            context.Roles = roles.ToList();
            context.IsSuperAdmin = roles.Any(r =>
                r.Equals("admin", StringComparison.OrdinalIgnoreCase) ||
                r.Equals("AdminCMI", StringComparison.OrdinalIgnoreCase) ||
                r.Equals("superadmin", StringComparison.OrdinalIgnoreCase));

            

            var actorTypeClaim = _currentUser.FindClaimValue(ActorClaimTypes.AssignedActorType);
            if (!string.IsNullOrWhiteSpace(actorTypeClaim))
            {
                var sanitizedClaim = actorTypeClaim.Trim().Replace("\"", ""); // remove extra quotes if any

                if (Enum.TryParse<ActorType>(sanitizedClaim, true, out var actorType))
                {
                    context.AssignedActorType = actorType;
                }
                else
                {
                    _logger.LogWarning(
                        "User {UserId} has invalid AssignedActorType claim: '{ClaimValue}'",
                        context.UserId,
                        actorTypeClaim
                    );
                }
            }

            if (context.IsSuperAdmin)
            {
                _logger.LogDebug("User {UserId} is SuperAdmin - full access granted", context.UserId);
                context.OperatorIds = new List<Guid>();
                context.PdvIds = new List<Guid>();
                context.TerminalIds = new List<Guid>();
                context.OperatorCodes = new List<string>();
                context.PdvCodes = new List<string>();
                context.TerminalCodes = new List<string>();
                _cachedContext = context;
                return context;
            }

            // Parse comma separated lists of IDs from claims
            context.OperatorIds = ParseGuidList(_currentUser.FindClaimValue(ActorClaimTypes.OperatorIds));
            context.PdvIds = ParseGuidList(_currentUser.FindClaimValue(ActorClaimTypes.PdvIds));
            context.TerminalIds = ParseGuidList(_currentUser.FindClaimValue(ActorClaimTypes.TerminalIds));

            context.OperatorCodes = ParseStringList(_currentUser.FindClaimValue(ActorClaimTypes.OperatorCodes));
            context.PdvCodes = ParseStringList(_currentUser.FindClaimValue(ActorClaimTypes.PdvCodes));
            context.TerminalCodes = ParseStringList(_currentUser.FindClaimValue(ActorClaimTypes.TerminalCodes));

            _logger.LogDebug(
                "Actor context for user {UserId}: Type={ActorType}, Operators={OpCount}, PDVs={PdvCount}, Terminals={TermCount}, Roles={Roles}",
                context.UserId,
                context.AssignedActorType,
                context.OperatorIds?.Count ?? 0,
                context.PdvIds?.Count ?? 0,
                context.TerminalIds?.Count ?? 0,
                string.Join(",", context.Roles ?? new List<string>())
            );

            _cachedContext = context;
            return context;
        }

        public bool IsSuperAdmin()
        {
            var context = GetCurrentActorContext();
            return context.IsSuperAdmin;
        }
        public bool HasActorAccess(Guid? operatorId = null, Guid? pdvId = null, Guid? terminalId = null)
        {
            var context = GetCurrentActorContext();
            var type = GetAssignedActorType();

            if (IsSuperAdmin())
                return true;

            bool result = type switch
            {
                ActorType.Operator => operatorId.HasValue && HasAccessToOperator(operatorId.Value),
                ActorType.PDV => pdvId.HasValue && HasAccessToPdv(pdvId.Value),
                ActorType.Terminal => terminalId.HasValue && HasAccessToTerminal(terminalId.Value),
                _ => false
            };

            // Debug logging
            _logger.LogDebug(
                "Checking Actor Access for User {UserId} - AssignedType={AssignedType}, OperatorId={OpId}, PdvId={PdvId}, TerminalId={TermId}, Result={Result}",
                context.UserId,
                type,
                operatorId,
                pdvId,
                terminalId,
                result
            );

            return result;
        }

        public bool HasAccessToActor(Guid actorId, ActorType type)
        {
            return type switch
            {
                ActorType.Operator => HasAccessToOperator(actorId),
                ActorType.PDV => HasAccessToPdv(actorId),
                ActorType.Terminal => HasAccessToTerminal(actorId),
                _ => false
            };
        }

        public bool HasAccessToOperator(Guid operatorId)
        {
            if (IsSuperAdmin())
                return true;

            var context = GetCurrentActorContext();
            return context.OperatorIds?.Contains(operatorId) ?? false;
        }

        public bool HasAccessToPdv(Guid pdvId)
        {
            if (IsSuperAdmin())
                return true;

            var context = GetCurrentActorContext();
            return context.PdvIds?.Contains(pdvId) ?? false;
        }

        public bool HasAccessToTerminal(Guid terminalId)
        {
            if (IsSuperAdmin())
                return true;

            var context = GetCurrentActorContext();
            return context.TerminalIds?.Contains(terminalId) ?? false;
        }

        public List<Guid> GetAccessibleOperatorIds()
        {
            var context = GetCurrentActorContext();

            // Super admin would need to query database for all operators
            if (context.IsSuperAdmin)
                return new List<Guid>();

            return context.OperatorIds ?? new List<Guid>();
        }

        public List<Guid> GetAccessiblePdvIds()
        {
            var context = GetCurrentActorContext();

            if (context.IsSuperAdmin)
                return new List<Guid>(); 

            return context.PdvIds ?? new List<Guid>();
        }

        public List<Guid> GetAccessibleTerminalIds()
        {
            var context = GetCurrentActorContext();

            if (context.IsSuperAdmin)
                return new List<Guid>(); 

            return context.TerminalIds ?? new List<Guid>();
        }
        public ActorType GetAssignedActorType()
        {
            var context = GetCurrentActorContext();
            return context.AssignedActorType;
        }

        private List<Guid> ParseGuidList(string claimValue)
        {
            if (string.IsNullOrWhiteSpace(claimValue))
                return new List<Guid>();

            var guids = new List<Guid>();
            var parts = claimValue.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);

            foreach (var part in parts)
            {
                if (Guid.TryParse(part.Trim(), out var guid))
                {
                    guids.Add(guid);
                }
                else
                {
                    _logger.LogWarning("Failed to parse GUID from claim value: {Value}", part);
                }
            }

            return guids;
        }

        private List<string> ParseStringList(string claimValue)
        {
            if (string.IsNullOrWhiteSpace(claimValue))
                return new List<string>();

            return claimValue
                .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(s => s.Trim()) 
                .ToList();             
        }

    }
}
