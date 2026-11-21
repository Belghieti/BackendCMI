using Volo.Abp.Application.Dtos;
using System;

namespace CMIBills.MerchantConfiguration.OperatorBillers
{
    public abstract class GetOperatorBillersInputBase : PagedAndSortedResultRequestDto
    {
        public string? FilterText { get; set; }

        public Guid? OperatorId { get; set; }
        public Guid? BillerId { get; set; }
        public string? RelationshipType { get; set; }
        public DateTime? StartDateMin { get; set; }
        public DateTime? StartDateMax { get; set; }
        public DateTime? EndDateMin { get; set; }
        public DateTime? EndDateMax { get; set; }
        public bool? IsActive { get; set; }

        public GetOperatorBillersInputBase()
        {

        }
    }
}