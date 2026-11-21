using Volo.Abp.Application.Dtos;
using System;

namespace CMIBills.MerchantConfiguration.TerminalOperatingSystems
{
    public abstract class GetTerminalOperatingSystemsInputBase : PagedAndSortedResultRequestDto
    {
        public string? FilterText { get; set; }

        public string? Name { get; set; }
        public string? Version { get; set; }
        public string? Vendor { get; set; }
        public DateTime? ReleaseDateMin { get; set; }
        public DateTime? ReleaseDateMax { get; set; }
        public DateTime? SupportEndDateMin { get; set; }
        public DateTime? SupportEndDateMax { get; set; }
        public string? Architecture { get; set; }
        public int? MinimumRamMin { get; set; }
        public int? MinimumRamMax { get; set; }
        public int? MinimumStorageMin { get; set; }
        public int? MinimumStorageMax { get; set; }
        public string? SecurityLevel { get; set; }
        public string? UpdateFrequency { get; set; }
        public bool? IsActive { get; set; }
        public string? LicenseType { get; set; }

        public GetTerminalOperatingSystemsInputBase()
        {

        }
    }
}