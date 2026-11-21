using System;
using System.Collections.Generic;

using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Entities;

namespace CMIBills.MerchantConfiguration.Actors
{
    public abstract class ActorDtoBase : FullAuditedEntityDto<Guid>, IHasConcurrencyStamp
    {
        public string Name { get; set; } = null!;
        public string Code { get; set; } = null!;
        public string Description { get; set; } = null!;
        public bool IsActive { get; set; }
        public Guid ActorTypeId { get; set; }

        public string ConcurrencyStamp { get; set; } = null!;

    }
}