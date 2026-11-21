using CMIBills.MerchantConfiguration.Enums;
using Volo.Abp.Application.Dtos;
using System;

namespace CMIBills.MerchantConfiguration.UserActorAssignments
{
    public abstract class UserActorAssignmentExcelDownloadDtoBase
    {
        public string DownloadToken { get; set; } = null!;

        public string? FilterText { get; set; }

        public Guid? UserId { get; set; }
        public Guid? ActorId { get; set; }
        public ActorType? AssignedActorType { get; set; }
        public bool? IsActive { get; set; }
        public Guid? AssignedBy { get; set; }
        public DateTime? ExpiresAtMin { get; set; }
        public DateTime? ExpiresAtMax { get; set; }
        public string? Reason { get; set; }

        public UserActorAssignmentExcelDownloadDtoBase()
        {

        }
    }
}