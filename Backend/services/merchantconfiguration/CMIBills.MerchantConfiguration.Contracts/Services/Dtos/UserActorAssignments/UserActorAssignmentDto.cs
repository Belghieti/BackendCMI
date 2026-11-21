using CMIBills.MerchantConfiguration.Enums;
using System;
using System.Collections.Generic;

using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Entities;

namespace CMIBills.MerchantConfiguration.UserActorAssignments
{
    public abstract class UserActorAssignmentDtoBase : FullAuditedEntityDto<Guid>, IHasConcurrencyStamp
    {
        public Guid UserId { get; set; }
        public Guid ActorId { get; set; }
        public ActorType AssignedActorType { get; set; }
        public bool IsActive { get; set; }
        public Guid? AssignedBy { get; set; }
        public DateTime? ExpiresAt { get; set; }
        public string? Reason { get; set; }

        public string ConcurrencyStamp { get; set; } = null!;

    }
}