using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.MerchantConfiguration.Services.Dtos.BillGroups
{
    public class CreateBillGroupSimpleInput
    {
        public List<Guid> BillIds { get; set; } = new();
    }

}
