using CMIBills.MerchantConfiguration.Enums;
using System;
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;

namespace CMIBills.MerchantConfiguration.UserActorAssignments
{
    public abstract class UserActorAssignmentCreateDtoBase
    {
        public Guid UserId { get; set; }
        public Guid ActorId { get; set; }
        public ActorType AssignedActorType { get; set; } = ((ActorType[])Enum.GetValues(typeof(ActorType)))[0];
        public bool IsActive { get; set; } = true;
        public Guid? AssignedBy { get; set; }
        public DateTime? ExpiresAt { get; set; }
        public string? Reason { get; set; }
    }
}