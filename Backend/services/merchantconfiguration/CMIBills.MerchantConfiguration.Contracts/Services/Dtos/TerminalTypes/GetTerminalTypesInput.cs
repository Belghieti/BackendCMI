using Volo.Abp.Application.Dtos;
using System;

namespace CMIBills.MerchantConfiguration.TerminalTypes
{
    public abstract class GetTerminalTypesInputBase : PagedAndSortedResultRequestDto
    {
        public string? FilterText { get; set; }

        public string? Name { get; set; }
        public string? Description { get; set; }
        public string? Category { get; set; }
        public string? SupportedOperations { get; set; }
        public string? SecurityFeatures { get; set; }
        public string? ConnectivityRequirements { get; set; }
        public string? PowerRequirements { get; set; }
        public string? EnvironmentalRequirements { get; set; }
        public string? ComplianceStandards { get; set; }
        public bool? IsActive { get; set; }

        public GetTerminalTypesInputBase()
        {

        }
    }
}