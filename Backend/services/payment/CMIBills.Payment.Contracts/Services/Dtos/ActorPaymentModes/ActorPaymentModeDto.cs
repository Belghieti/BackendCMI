using CMIBills.Payment.Enums.Actors;
using System;
using System.Collections.Generic;

using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Entities;

namespace CMIBills.Payment.ActorPaymentModes
{
    public abstract class ActorPaymentModeDtoBase : FullAuditedEntityDto<Guid>, IHasConcurrencyStamp
    {
        public Guid ActorId { get; set; }
        public int PaymentModeId { get; set; }
        public bool IsEnabled { get; set; }
        public ActorType ActorType { get; set; }
        public Guid? ActorTypeId { get; set; }

        public string ConcurrencyStamp { get; set; } = null!;

    }
}