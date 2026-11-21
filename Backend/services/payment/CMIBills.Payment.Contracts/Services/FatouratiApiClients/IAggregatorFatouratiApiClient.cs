using CMIBills.Payment.Services.Dtos.HttpCommunications.Fatourati;
using CMIBills.Payment.Services.Dtos.HttpCommunications.FatouratiAggregator;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.Payment.Services.FatouratiApiClients
{
    public interface IAggregatorFatouratiApiClient
    {
        Task<LastTokenResponseDto> GetLastTokenAsync(string pdvCode, long terminalId, string serialNumber = null);
    }
}
