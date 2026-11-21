using Volo.Abp.Application.Dtos;
using System;

namespace CMIBills.POSAuthentication.Actors
{
    public abstract class GetActorsInputBase : PagedAndSortedResultRequestDto
    {
        public string? FilterText { get; set; }

        public string? Name { get; set; }
        public string? Code { get; set; }
        public string? Description { get; set; }
        public bool? IsActive { get; set; }
        public string? ActorTypeId { get; set; }

        public List<Guid>? ActorIds { get; set; } = new List<Guid>();
    }
}