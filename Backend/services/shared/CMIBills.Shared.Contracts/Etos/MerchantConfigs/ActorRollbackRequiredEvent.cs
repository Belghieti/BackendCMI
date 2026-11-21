using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Volo.Abp.EventBus;

namespace CMIBills.Shared.Etos.MerchantConfigs
{
    [EventName("MerchantConfig.Actor.RollbackRequired")]
    public class ActorRollbackRequiredEvent
    {
        public Guid ActorId { get; set; }
        public string OriginalName { get; set; }
        public string OriginalCode { get; set; }
        public string OriginalDescription { get; set; }
        public bool OriginalIsActive { get; set; }
    }
}
