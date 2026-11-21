using Volo.Abp.Application.Dtos;
using System;

namespace CMIBills.MerchantConfiguration.Bills
{
    public abstract class GetBillsInputBase : PagedAndSortedResultRequestDto
    {
        public string? FilterText { get; set; }

        public Guid? BillerId { get; set; }
        public string? Reference { get; set; }
        public string? ExternalReference { get; set; }
        public string? Name { get; set; }
        public string? Description { get; set; }
        public string? Category { get; set; }
        public string? Currency { get; set; }
        public string? Priority { get; set; }
        public string? Status { get; set; }
        public string? FtouratiId { get; set; }
        public DateTime? SyncDateMin { get; set; }
        public DateTime? SyncDateMax { get; set; }
        public bool? IsActive { get; set; }
        public string? Notes { get; set; }

        public GetBillsInputBase()
        {

        }
    }
}