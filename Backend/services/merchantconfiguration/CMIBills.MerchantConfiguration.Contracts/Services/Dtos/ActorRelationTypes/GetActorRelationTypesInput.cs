using Volo.Abp.Application.Dtos;
using System;

namespace CMIBills.MerchantConfiguration.ActorRelationTypes
{
    public abstract class GetActorRelationTypesInputBase : PagedAndSortedResultRequestDto
    {
        public string? FilterText { get; set; }

        public string? Code { get; set; }
        public string? Label { get; set; }
        public string? Description { get; set; }
        public bool? IsActive { get; set; }
        public bool? IsBidirectional { get; set; }

        public GetActorRelationTypesInputBase()
        {

        }
    }
}