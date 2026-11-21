using CMIBills.Shared.Authorization.Dtos;
using CMIBills.Shared.Authorization.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.Shared.Authorization.Interfaces.ActorContexts
{
    public interface IActorContextService
    {

        ActorContext GetCurrentActorContext();
        bool IsSuperAdmin();
        bool HasActorAccess(Guid? operatorId = null, Guid? pdvId = null, Guid? terminalId = null);
        bool HasAccessToActor(Guid actorId, ActorType type);
        bool HasAccessToOperator(Guid operatorId);
        bool HasAccessToPdv(Guid pdvId);
        bool HasAccessToTerminal(Guid terminalId);
        List<Guid> GetAccessibleOperatorIds();
        List<Guid> GetAccessiblePdvIds();
        List<Guid> GetAccessibleTerminalIds();
        ActorType GetAssignedActorType();
    }
}
