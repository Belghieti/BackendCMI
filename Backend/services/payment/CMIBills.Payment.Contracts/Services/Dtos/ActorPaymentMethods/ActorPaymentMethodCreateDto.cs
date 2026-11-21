using CMIBills.Payment.Enums.Payments;
using System;
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;

namespace CMIBills.Payment.ActorPaymentMethods
{
    public abstract class ActorPaymentMethodCreateDtoBase
    {
        public Guid ActorId { get; set; }
        public Guid PaymentMethodId { get; set; }
        public bool IsEnabled { get; set; } = true;
        public string? Configuration { get; set; }
        public decimal FeesOverride { get; set; }
        public string? LimitsOverride { get; set; }
        public PaymentFlowType? SupportedPaymentFlows { get; set; }
    }
}