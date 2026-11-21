using Volo.Abp.Application.Dtos;
using System;

namespace CMIBills.MerchantConfiguration.PdvTypes
{
    public abstract class GetPdvTypesInputBase : PagedAndSortedResultRequestDto
    {
        public string? FilterText { get; set; }

        public string? Code { get; set; }
        public string? Label { get; set; }
        public string? Description { get; set; }
        public bool? IsActive { get; set; }

        public GetPdvTypesInputBase()
        {

        }
    }
}