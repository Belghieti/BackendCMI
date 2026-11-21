using CMIBills.Shared.Authorization.Enums;
using CMIBills.Shared.Authorization.Interfaces.Filters;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;

namespace CMIBills.Shared.Authorization.Dtos
{
    public class ActorFilter : IActorFilter, IScopedDependency
    {
        public IReadOnlyList<Guid> OperatorIds { get; set; } = new List<Guid>();
        public IReadOnlyList<Guid> PdvIds { get; set; } = new List<Guid>();
        public IReadOnlyList<Guid> TerminalIds { get; set; } = new List<Guid>();
        public IReadOnlyList<string> OperatorCodes { get; set; } = new List<string>();
        public IReadOnlyList<string> PdvCodes { get; set; } = new List<string>();
        public IReadOnlyList<string> TerminalCodes { get; set; } = new List<string>();
        public ActorType AssignedActorType { get; set; }
        public bool IsSuperAdmin { get; set; }
        public bool IsEnabled { get; set; }
    }
}
