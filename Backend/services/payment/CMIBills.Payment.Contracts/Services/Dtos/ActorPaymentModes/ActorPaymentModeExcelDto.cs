using CMIBills.Payment.Enums.Actors;
using System;

namespace CMIBills.Payment.ActorPaymentModes
{
    public abstract class ActorPaymentModeExcelDtoBase
    {
        public Guid ActorId { get; set; }
        public int PaymentModeId { get; set; }
        public bool IsEnabled { get; set; }
        public ActorType ActorType { get; set; }
        public Guid? ActorTypeId { get; set; }
    }
}