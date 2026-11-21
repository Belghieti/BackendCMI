using System;
using System.Collections.Generic;

using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Entities;

namespace CMIBills.MerchantConfiguration.Bills
{
    public abstract class BillDtoBase : FullAuditedEntityDto<Guid>, IHasConcurrencyStamp
    {
        public Guid BillerId { get; set; }
        public string Reference { get; set; } = null!;
        public string ExternalReference { get; set; } = null!;
        public string Name { get; set; } = null!;
        public string? Description { get; set; }
        public string? Category { get; set; }
        public string? Currency { get; set; }
        public string? Priority { get; set; }
        public string? Status { get; set; }
        public string? FtouratiId { get; set; }
        public DateTime SyncDate { get; set; }
        public bool IsActive { get; set; }
        public string? Notes { get; set; }

        public string ConcurrencyStamp { get; set; } = null!;

    }
}