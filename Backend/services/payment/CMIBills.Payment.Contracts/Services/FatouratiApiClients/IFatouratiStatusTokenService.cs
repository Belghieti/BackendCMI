using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.Payment.Services.FatouratiApiClients
{
    public interface IFatouratiStatusTokenService
    {
        Task<string> GetAccessTokenAsync();
    }
}
