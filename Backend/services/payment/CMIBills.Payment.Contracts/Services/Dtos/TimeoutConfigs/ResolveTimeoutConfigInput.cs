using CMIBills.Payment.Enums.Actors;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.Payment.Services.Dtos.TimeoutConfigs
{
    public class ResolveTimeoutConfigInput
    {
        public ActorType? ActorType { get; set; }
        public Guid? ActorId { get; set; }

        public ResolveTimeoutConfigInput() { }

        public ResolveTimeoutConfigInput(ActorType actorType, Guid actorId)
        {
            ActorType = actorType;
            ActorId = actorId;
        }
    }
}
