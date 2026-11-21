using CMIBills.Payment.Services.Dtos.HttpCommunications.Fatourati;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.Payment.Services.FatouratiApiClients
{
    public interface IFatouratiSetAnnulationService
    {
        Task<SetAnnulationResponse> ExecuteAsync(SetAnnulationRequest request, int? timeoutSeconds = null);
    }
}
