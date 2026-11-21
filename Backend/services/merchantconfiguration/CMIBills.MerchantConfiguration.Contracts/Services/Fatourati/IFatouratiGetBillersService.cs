using CMIBills.MerchantConfiguration.Services.Fatourati.Dtos;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.MerchantConfiguration.Services.Fatourati
{
    public interface IFatouratiGetBillersService
    {
        Task<GetBillersResponse> ExecuteAsync(GetBillersRequest request);
    }
}
