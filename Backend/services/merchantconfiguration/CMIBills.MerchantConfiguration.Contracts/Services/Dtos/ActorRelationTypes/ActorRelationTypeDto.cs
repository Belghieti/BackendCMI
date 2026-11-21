using System;
using System.Collections.Generic;

using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Entities;

namespace CMIBills.MerchantConfiguration.ActorRelationTypes
{
    public abstract class ActorRelationTypeDtoBase : AuditedEntityDto<Guid>, IHasConcurrencyStamp
    {
        public string? Code { get; set; }
        public string Label { get; set; } = null!;
        public string? Description { get; set; }
        public bool IsActive { get; set; }
        public bool IsBidirectional { get; set; }

        public string ConcurrencyStamp { get; set; } = null!;

    }
}