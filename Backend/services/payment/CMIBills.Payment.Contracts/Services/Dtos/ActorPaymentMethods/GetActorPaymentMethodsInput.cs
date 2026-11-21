using CMIBills.Payment.Enums.Payments;
using Volo.Abp.Application.Dtos;
using System;

namespace CMIBills.Payment.ActorPaymentMethods
{
    public abstract class GetActorPaymentMethodsInputBase : PagedAndSortedResultRequestDto
    {
        public string? FilterText { get; set; }

        public Guid? ActorId { get; set; }
        public Guid? PaymentMethodId { get; set; }
        public bool? IsEnabled { get; set; }
        public string? Configuration { get; set; }
        public decimal? FeesOverrideMin { get; set; }
        public decimal? FeesOverrideMax { get; set; }
        public string? LimitsOverride { get; set; }
        public PaymentFlowType? SupportedPaymentFlows { get; set; }

        public GetActorPaymentMethodsInputBase()
        {

        }
    }
}