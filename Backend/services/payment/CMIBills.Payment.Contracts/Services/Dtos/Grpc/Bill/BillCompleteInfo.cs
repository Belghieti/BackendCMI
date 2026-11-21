using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.Payment.Services.Dtos.Grpc.Bill
{
    public class BillCompleteInfo
    {
        // Bill Information (no Actor/ActorType since Bill doesn't inherit from Actor)
        public Guid BillId { get; set; }
        public Guid? TenantId { get; set; }
        public Guid BillerId { get; set; }
        public string Reference { get; set; }
        public string ExternalReference { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public string Category { get; set; }
        public string Currency { get; set; }
        public string Priority { get; set; }
        public string Status { get; set; }
        public string FtouratiId { get; set; }
        public DateTime SyncDate { get; set; }
        public bool IsActive { get; set; }
        public string Notes { get; set; }
    }
}
