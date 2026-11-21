using System;
using System.Collections.Generic;

using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Entities;

namespace CMIBills.MerchantConfiguration.TerminalCapacities
{
    public abstract class TerminalCapacityDtoBase : AuditedEntityDto<Guid>, IHasConcurrencyStamp
    {
        public string Name { get; set; } = null!;
        public string Description { get; set; } = null!;
        public string CapacityType { get; set; } = null!;
        public long MaxValue { get; set; }
        public string Unit { get; set; } = null!;
        public string MeasurementMethod { get; set; } = null!;
        public long BenchmarkValue { get; set; }
        public bool IsActive { get; set; }

        public string ConcurrencyStamp { get; set; } = null!;

    }
}