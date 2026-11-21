using System;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Entities;

namespace CMIBills.MerchantConfiguration.FatouratiSystemKeys
{
    public abstract class FatouratiSystemKeyDtoBase : FullAuditedEntityDto<Guid>, IHasConcurrencyStamp
    {
        public string AquereurID { get; set; } = null!;
        public string TypeCanal { get; set; } = null!;
        public string ModeID { get; set; } = null!;
        public string? Label { get; set; }
        public bool IsActive { get; set; }

        public string ConcurrencyStamp { get; set; } = null!;
    }
}
