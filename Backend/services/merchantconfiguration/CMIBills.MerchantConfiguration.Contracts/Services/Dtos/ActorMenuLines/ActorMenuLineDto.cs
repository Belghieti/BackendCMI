using CMIBills.MerchantConfiguration.Enums;
using System;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Entities;

namespace CMIBills.MerchantConfiguration.ActorMenuLines
{
    public class ActorMenuLineDto : FullAuditedEntityDto<Guid>, IHasConcurrencyStamp
    {
        public Guid ActorId { get; set; }
        public int MenuLineId { get; set; }
        public bool IsEnabled { get; set; }
        public ActorType ActorType { get; set; }
        public Guid? ActorTypeId { get; set; }

        public string ConcurrencyStamp { get; set; } = null!;
    }
}
