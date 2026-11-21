using CMIBills.MerchantConfiguration.Enums;
using System;

namespace CMIBills.MerchantConfiguration.UserActorAssignments
{
    public abstract class UserActorAssignmentExcelDtoBase
    {
        public Guid UserId { get; set; }
        public Guid ActorId { get; set; }
        public ActorType AssignedActorType { get; set; }
        public bool IsActive { get; set; }
        public Guid? AssignedBy { get; set; }
        public DateTime? ExpiresAt { get; set; }
        public string? Reason { get; set; }
    }
}