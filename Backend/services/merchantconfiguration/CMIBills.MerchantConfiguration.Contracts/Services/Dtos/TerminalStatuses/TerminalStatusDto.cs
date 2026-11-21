using System;
using System.Collections.Generic;

using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Entities;

namespace CMIBills.MerchantConfiguration.TerminalStatuses
{
    public abstract class TerminalStatusDtoBase : AuditedEntityDto<Guid>, IHasConcurrencyStamp
    {
        public string Code { get; set; } = null!;
        public string Label { get; set; } = null!;
        public string Description { get; set; } = null!;
        public bool IsActive { get; set; }

        public string ConcurrencyStamp { get; set; } = null!;

    }
}