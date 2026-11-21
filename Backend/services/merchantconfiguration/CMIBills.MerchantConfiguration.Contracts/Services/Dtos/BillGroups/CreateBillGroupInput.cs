using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.MerchantConfiguration.Services.Dtos.BillGroups
{
    public class CreateBillGroupInput
    {
        public Guid EntityId { get; set; } // PDV ID or Terminal ID
        public List<Guid> BillIds { get; set; } = new();
        public bool IsPdv { get; set; } // true for PDV, false for Terminal
    }
}
