using CMIBills.MerchantConfiguration.Enums;
using System;

namespace CMIBills.MerchantConfiguration.ActorMenuLines
{
    public class ActorMenuLine : ActorMenuLineBase
    {
        protected ActorMenuLine()
        {

        }

        public ActorMenuLine(Guid id, Guid actorId, int menuLineId, bool isEnabled, ActorType actorType, Guid? actorTypeId = null)
            : base(id, actorId, menuLineId, isEnabled, actorType, actorTypeId)
        {
        }

        //Write your custom code...
    }
}
