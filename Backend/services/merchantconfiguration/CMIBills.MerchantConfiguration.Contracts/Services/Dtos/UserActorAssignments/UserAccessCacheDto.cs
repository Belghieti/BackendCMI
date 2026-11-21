using CMIBills.MerchantConfiguration.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.MerchantConfiguration.Services.Dtos.UserActorAssignments
{
    public class UserAccessCacheDto
    {
        public Guid UserId { get; set; }

        public List<Guid> OperatorIds { get; set; } = new();
        public List<Guid> PdvIds { get; set; } = new();
        public List<Guid> TerminalIds { get; set; } = new();

        public List<string> OperatorCodes { get; set; } = new();
        public List<string> PdvCodes { get; set; } = new();
        public List<string> TerminalCodes { get; set; } = new();

        public ActorType? AssignedActorType { get; set; }
        public int AccessTokenTtlMinutes { get; set; }
        public int RefreshTokenTtlMinutes { get; set; }
        public DateTime CalculatedAt { get; set; }

        public bool IsEmpty =>
            OperatorIds.Count == 0 &&
            PdvIds.Count == 0 &&
            TerminalIds.Count == 0;
    }

}
