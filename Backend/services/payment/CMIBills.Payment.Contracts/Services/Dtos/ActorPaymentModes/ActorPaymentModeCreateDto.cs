using CMIBills.Payment.Enums.Actors;
using System;
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;

namespace CMIBills.Payment.ActorPaymentModes
{
    public abstract class ActorPaymentModeCreateDtoBase
    {
        public Guid ActorId { get; set; }
        public int PaymentModeId { get; set; }
        public bool IsEnabled { get; set; } = true;
        public ActorType ActorType { get; set; } = ((ActorType[])Enum.GetValues(typeof(ActorType)))[0];
        public Guid? ActorTypeId { get; set; }
    }
}