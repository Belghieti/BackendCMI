using CMIBills.Shared.Authorization.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.Shared.Authorization.Dtos
{
    public class ActorContext
    {
        public Guid UserId { get; set; }
        public ActorType AssignedActorType { get; set; }
        public List<Guid>? OperatorIds { get; set; }
        public List<Guid>? PdvIds { get; set; }
        public List<Guid>? TerminalIds { get; set; }
        public List<string>? OperatorCodes { get; set; }
        public List<string>? PdvCodes { get; set; }
        public List<string>? TerminalCodes { get; set; }
        public List<string>? Roles { get; set; }
        public bool IsSuperAdmin { get; set; }
        public DateTime? CalculatedAt { get; set; }

        public bool HasOperatorAccess => IsSuperAdmin || AssignedActorType == ActorType.Operator;
        public bool HasPdvAccess => IsSuperAdmin || AssignedActorType == ActorType.PDV;
        public bool HasTerminalAccess => IsSuperAdmin || AssignedActorType == ActorType.Terminal;

        public bool IsEmpty => !IsSuperAdmin &&
                               !OperatorIds.Any() &&
                               !PdvIds.Any() &&
                               !TerminalIds.Any();
    }
}
