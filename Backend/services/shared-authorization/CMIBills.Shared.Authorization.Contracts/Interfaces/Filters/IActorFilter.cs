using CMIBills.Shared.Authorization.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.Shared.Authorization.Interfaces.Filters
{
    public interface IActorFilter
    {

        bool IsSuperAdmin { get; }
        bool IsEnabled { get; }
        ActorType AssignedActorType { get; set; }
        IReadOnlyList<Guid> OperatorIds { get; }
        IReadOnlyList<Guid> PdvIds { get; }
        IReadOnlyList<Guid> TerminalIds { get; }
        IReadOnlyList<string> OperatorCodes { get; }
        IReadOnlyList<string> PdvCodes { get; }
        IReadOnlyList<string> TerminalCodes { get; }
    }
}
