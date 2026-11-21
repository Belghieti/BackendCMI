using Volo.Abp.Application.Dtos;
using System;

namespace CMIBills.MerchantConfiguration.TerminalBrands
{
    public abstract class GetTerminalBrandsInputBase : PagedAndSortedResultRequestDto
    {
        public string? FilterText { get; set; }

        public string? Name { get; set; }
        public string? Manufacturer { get; set; }
        public string? Country { get; set; }
        public string? Website { get; set; }
        public string? SupportEmail { get; set; }
        public string? SupportPhone { get; set; }
        public bool? IsActive { get; set; }
        public string? CertificationLevel { get; set; }
        public int? WarrantyPeriodMin { get; set; }
        public int? WarrantyPeriodMax { get; set; }

        public GetTerminalBrandsInputBase()
        {

        }
    }
}