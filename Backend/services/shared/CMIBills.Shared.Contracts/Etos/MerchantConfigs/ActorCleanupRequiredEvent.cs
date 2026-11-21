using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Volo.Abp.EventBus;

namespace CMIBills.Shared.Etos.MerchantConfigs
{
    [EventName("MerchantConfig.Actor.CleanupRequired")]
    public class ActorCleanupRequiredEvent
    {
        public Guid ActorId { get; set; }
        public string Reason { get; set; }
    }
}
