using System;
using System.Collections.Generic;

using Volo.Abp.Application.Dtos;

namespace CMIBills.Creances.Bills
{
    public abstract class BillDtoBase : FullAuditedEntityDto<Guid>
    {
        public Guid BillerId { get; set; }
        public string Reference { get; set; } = null!;
        public string ExternalReference { get; set; } = null!;
        public string Name { get; set; } = null!;
        public string Description { get; set; } = null!;
        public string Category { get; set; } = null!;
        public string Currency { get; set; } = null!;
        public string Priority { get; set; } = null!;
        public string Status { get; set; } = null!;
        public string FtouratiId { get; set; } = null!;
        public DateTime SyncDate { get; set; }
        public bool IsActive { get; set; }
        public string Notes { get; set; } = null!;

    }
}