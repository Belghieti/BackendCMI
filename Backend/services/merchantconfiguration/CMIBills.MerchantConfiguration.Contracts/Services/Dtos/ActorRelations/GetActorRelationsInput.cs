using Volo.Abp.Application.Dtos;
using System;

namespace CMIBills.MerchantConfiguration.ActorRelations
{
    public abstract class GetActorRelationsInputBase : PagedAndSortedResultRequestDto
    {
        public string? FilterText { get; set; }

        public Guid? FromActorId { get; set; }
        public Guid? ToActorId { get; set; }
        public Guid? RelationTypeId { get; set; }
        public bool? IsActive { get; set; }
        public DateTime? ValidFromMin { get; set; }
        public DateTime? ValidFromMax { get; set; }
        public DateTime? ValidUntilMin { get; set; }
        public DateTime? ValidUntilMax { get; set; }

        public GetActorRelationsInputBase()
        {

        }
    }
}