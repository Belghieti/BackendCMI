using CMIBills.Payment.Enums.Actors;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.Payment.Services.Dtos.TimeoutConfigs
{
    public class CreateTimeoutConfigDto
    {
        [Required]
        [StringLength(128)]
        public string Code { get; set; }

        public ActorType? ActorType { get; set; }

        public Guid? ActorId { get; set; }

        public bool IsDefault { get; set; }

        [Required]
        [Range(1, int.MaxValue)]
        public int SyncTimeoutSeconds { get; set; }

        [Required]
        [Range(0, int.MaxValue)]
        public int SyncRetriesNumber { get; set; }

        [Required]
        [Range(0, int.MaxValue)]
        public int SyncRetryDelayMs { get; set; }

        [Required]
        public bool AsyncEnabled { get; set; }

        [Required]
        public string AsyncStepDelaysJson { get; set; }

        [Required]
        [Range(0, int.MaxValue)]
        public int MaxSyncConsultationRetries { get; set; }

        public bool IsEnabled { get; set; } = true;
    }
}
