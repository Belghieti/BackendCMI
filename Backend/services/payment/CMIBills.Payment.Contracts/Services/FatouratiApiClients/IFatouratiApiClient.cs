using CMIBills.Payment.Services.Dtos.HttpCommunications.Fatourati;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.Payment.Services.FatouratiApiClients
{
    public interface IFatouratiApiClient
    {
        Task<GetImpayesResponse> GetPaymentDetailsAsync(GetImpayesRequest request, int? timeoutSeconds = null);

        Task<SetConfirmationResponse> SetConfirmationAsync(SetConfirmationRequest request, int? timeoutSeconds = null);

        Task<SetAnnulationResponse> SetAnnulationAsync(SetAnnulationRequest request, int? timeoutSeconds = null);

    }
}
