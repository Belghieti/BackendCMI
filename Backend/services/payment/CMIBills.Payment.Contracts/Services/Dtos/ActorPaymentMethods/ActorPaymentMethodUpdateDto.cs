using CMIBills.Payment.Enums.Payments;
using System;
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;
using Volo.Abp.Domain.Entities;

namespace CMIBills.Payment.ActorPaymentMethods
{
    public abstract class ActorPaymentMethodUpdateDtoBase : IHasConcurrencyStamp
    {
        public Guid ActorId { get; set; }
        public Guid PaymentMethodId { get; set; }
        public bool IsEnabled { get; set; }
        public string? Configuration { get; set; }
        public decimal FeesOverride { get; set; }
        public string? LimitsOverride { get; set; }
        public PaymentFlowType? SupportedPaymentFlows { get; set; }

        public string ConcurrencyStamp { get; set; } = null!;
    }
}