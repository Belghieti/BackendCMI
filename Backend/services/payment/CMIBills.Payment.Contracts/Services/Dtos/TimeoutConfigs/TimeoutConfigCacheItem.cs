using CMIBills.Payment.Enums.Actors;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.Payment.Services.Dtos.TimeoutConfigs
{
    [Serializable]
    public class TimeoutConfigCacheItem
    {
        public Guid Id { get; set; }
        public string Code { get; set; }
        public ActorType? ActorType { get; set; }
        public Guid? ActorId { get; set; }
        public bool IsDefault { get; set; }
        public int SyncTimeoutSeconds { get; set; }
        public int SyncRetriesNumber { get; set; }
        public int SyncRetryDelayMs { get; set; }
        public bool AsyncEnabled { get; set; }
        public string AsyncStepDelaysJson { get; set; }
        public int MaxSyncConsultationRetries { get; set; }
        public bool IsEnabled { get; set; }
    }
}
