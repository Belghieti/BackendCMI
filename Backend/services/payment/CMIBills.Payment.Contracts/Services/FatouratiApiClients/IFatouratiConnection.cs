using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.Payment.Services.FatouratiApiClients
{
    public interface IFatouratiConnection
    {
        Task<string> PostSoapAsync(string soapEnvelope, int? timeoutSeconds = null);
    }
}
