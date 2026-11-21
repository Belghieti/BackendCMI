using CMIBills.MerchantConfiguration.Enums;
using System;
using Volo.Abp.Application.Dtos;

namespace CMIBills.MerchantConfiguration.ActorMenuLines
{
    public class GetActorMenuLinesInput : PagedAndSortedResultRequestDto
    {
        public string? FilterText { get; set; }
        public Guid? ActorId { get; set; }
        public int? MenuLineId { get; set; }
        public bool? IsEnabled { get; set; }
        public ActorType? ActorType { get; set; }
        public Guid? ActorTypeId { get; set; }
    }
}
