using CMIBills.MerchantConfiguration.Bills;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.MerchantConfiguration.Services.Dtos.Billers
{
    public class BillerWithActorAndWithBillsDto : BillerWithActorDto
    {
        public List<BillDto> Bills { get; set; } = new List<BillDto>();
        public int TotalBills { get; set; }
    }
}
