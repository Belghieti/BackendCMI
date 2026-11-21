using CMIBills.Payment.Enums.Actors;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;

namespace CMIBills.Payment.Services.Dtos.TimeoutConfigs
{
    public class TimeoutConfigDto : FullAuditedEntityDto<Guid>
    {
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
