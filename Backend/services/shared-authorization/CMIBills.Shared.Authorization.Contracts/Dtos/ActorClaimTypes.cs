using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.Shared.Authorization.Dtos
{
    public static class ActorClaimTypes
    {
        public const string AssignedActorType = "assigned_actor_type";
        public const string OperatorIds = "user_operators";
        public const string PdvIds = "user_pdvs";
        public const string TerminalIds = "user_terminals";
        public const string OperatorCodes = "user_operator_codes";
        public const string PdvCodes = "user_pdv_codes";
        public const string TerminalCodes = "user_terminal_codes";
        public const string Roles = "role";
    }
}
