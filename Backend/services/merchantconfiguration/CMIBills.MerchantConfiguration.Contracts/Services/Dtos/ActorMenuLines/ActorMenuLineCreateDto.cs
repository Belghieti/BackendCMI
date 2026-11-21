using CMIBills.MerchantConfiguration.Enums;
using System;
using System.ComponentModel.DataAnnotations;

namespace CMIBills.MerchantConfiguration.ActorMenuLines
{
    public class ActorMenuLineCreateDto
    {
        [Required]
        public Guid ActorId { get; set; }

        [Required]
        public int MenuLineId { get; set; }

        public bool IsEnabled { get; set; }

        [Required]
        public ActorType ActorType { get; set; }

        public Guid? ActorTypeId { get; set; }
    }
}
