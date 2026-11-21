using Volo.Abp.Application.Dtos;
using System;

namespace CMIBills.MerchantConfiguration.TerminalCapacities
{
    public abstract class GetTerminalCapacitiesInputBase : PagedAndSortedResultRequestDto
    {
        public string? FilterText { get; set; }

        public string? Name { get; set; }
        public string? Description { get; set; }
        public string? CapacityType { get; set; }
        public long? MaxValueMin { get; set; }
        public long? MaxValueMax { get; set; }
        public string? Unit { get; set; }
        public string? MeasurementMethod { get; set; }
        public long? BenchmarkValueMin { get; set; }
        public long? BenchmarkValueMax { get; set; }
        public bool? IsActive { get; set; }

        public GetTerminalCapacitiesInputBase()
        {

        }
    }
}