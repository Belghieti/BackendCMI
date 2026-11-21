using Volo.Abp.Application.Dtos;

namespace CMIBills.MerchantConfiguration.FatouratiSystemKeys
{
    public abstract class GetFatouratiSystemKeysInputBase : PagedAndSortedResultRequestDto
    {
        public string? FilterText { get; set; }
        public string? AquereurID { get; set; }
        public string? TypeCanal { get; set; }
        public string? ModeID { get; set; }
        public bool? IsActive { get; set; }

        public GetFatouratiSystemKeysInputBase()
        {
        }
    }
}
