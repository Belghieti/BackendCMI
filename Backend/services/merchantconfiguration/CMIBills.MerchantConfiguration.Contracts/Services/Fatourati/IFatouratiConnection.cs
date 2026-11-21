using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.MerchantConfiguration.Services.Fatourati
{
    public interface IFatouratiConnection
    {
        Task<string> PostSoapAsync(string soapEnvelope, string operationName = "Unknown");
    }
}
