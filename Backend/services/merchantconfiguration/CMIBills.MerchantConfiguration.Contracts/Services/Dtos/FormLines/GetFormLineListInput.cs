using Volo.Abp.Application.Dtos;
using System;

namespace CMIBills.MerchantConfiguration.FormLines
{
    public class GetFormLineListInput : PagedAndSortedResultRequestDto
    {
        public Guid FormId { get; set; }
    }
}