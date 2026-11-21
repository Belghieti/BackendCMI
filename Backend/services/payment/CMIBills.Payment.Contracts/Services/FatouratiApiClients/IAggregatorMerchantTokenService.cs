using CMIBills.Payment.Services.Dtos.HttpCommunications.FatouratiAggregator;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.Payment.Services.FatouratiApiClients
{
    public interface IAggregatorMerchantTokenService
    {
        Task<string> GetAccessTokenAsync();
        string GenerateSignature(string merchantCode, string storeCode, GenerateTokenRequestDto request);
    }
}
