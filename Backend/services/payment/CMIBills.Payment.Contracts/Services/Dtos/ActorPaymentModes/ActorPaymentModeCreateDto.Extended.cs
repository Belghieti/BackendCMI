using CMIBills.Payment.Enums.Actors;
using CMIBills.Payment.Enums.Authorization;
namespace CMIBills.Payment.ActorPaymentModes
{
    public class ActorPaymentModeCreateDto : ActorPaymentModeCreateDtoBase
    {
        /// <summary>Data-driven auth requirement for this (actor × mode). Null = inherit / legacy fallback.</summary>
        public PaymentAuthRequirement? AuthRequirement { get; set; }
    }
}