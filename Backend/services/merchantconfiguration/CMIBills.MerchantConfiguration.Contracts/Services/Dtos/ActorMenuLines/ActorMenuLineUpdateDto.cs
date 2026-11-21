using CMIBills.MerchantConfiguration.Enums;
using System;
using System.ComponentModel.DataAnnotations;
using Volo.Abp.Domain.Entities;

namespace CMIBills.MerchantConfiguration.ActorMenuLines
{
    public class ActorMenuLineUpdateDto : IHasConcurrencyStamp
    {
        [Required]
        public Guid ActorId { get; set; }

        [Required]
        public int MenuLineId { get; set; }

        public bool IsEnabled { get; set; }

        [Required]
        public ActorType ActorType { get; set; }

        public Guid? ActorTypeId { get; set; }

        public string ConcurrencyStamp { get; set; } = null!;
    }
}
