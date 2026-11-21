using CMIBills.MerchantConfiguration.Enums;
using System;
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;
using Volo.Abp.Domain.Entities;

namespace CMIBills.MerchantConfiguration.ActorPaymentMethods
{
    public abstract class ActorPaymentMethodUpdateDtoBase : IHasConcurrencyStamp
    {
        public Guid ActorId { get; set; }
        public Guid PaymentMethodId { get; set; }
        [Required]
        public bool IsEnabled { get; set; }
        [Required]
        public string Configuration { get; set; } = null!;
        [Required]
        public decimal FeesOverride { get; set; }
        [Required]
        public string LimitsOverride { get; set; } = null!;
        public PaymentFlowType? SupportedFlows { get; set; }

        public string ConcurrencyStamp { get; set; } = null!;
    }
}