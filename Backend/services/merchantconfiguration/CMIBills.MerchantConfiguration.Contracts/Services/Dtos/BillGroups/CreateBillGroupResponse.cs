using CMIBills.MerchantConfiguration.BillGroups;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.MerchantConfiguration.Services.Dtos.BillGroups
{
    public class CreateBillGroupResponse
    {
        public List<BillGroupDto> BillGroups { get; set; } = new();
        public string GroupCode { get; set; }
        public bool Success { get; set; }
        public string Message { get; set; }
        public bool IsNewGroup { get; set; }
    }
}
