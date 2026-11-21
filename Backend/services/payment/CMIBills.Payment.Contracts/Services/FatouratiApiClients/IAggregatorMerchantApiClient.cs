using CMIBills.Payment.Services.Dtos.HttpCommunications.Fatourati;
using CMIBills.Payment.Services.Dtos.HttpCommunications.FatouratiAggregator;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.Payment.Services.FatouratiApiClients
{
    public interface IAggregatorMerchantApiClient
    {
        Task<GenerateTokenResponseDto> GeneratePaymentTokenAsync(string merchantCode, string storeCode, GenerateTokenRequestDto request);
    }
}
