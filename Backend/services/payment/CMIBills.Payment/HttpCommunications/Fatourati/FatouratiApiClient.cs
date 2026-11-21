using System;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.ServiceModel;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;
using CMIBills.Payment.Payments;
using CMIBills.Payment.Services.Dtos.HttpCommunications.Fatourati;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.Application.Services;
using static CMIBills.Payment.Permissions.PaymentPermissions;

namespace CMIBills.Payment.Services.FatouratiApiClients
{
    [RemoteService(IsEnabled = false)]
    public class FatouratiApiClient : ApplicationService, IFatouratiApiClient
    {
        private readonly IFatouratiConnection _connection;
        private readonly IFatouratiGetImpayesService _getImpayesService;
        private readonly IFatouratiSetConfirmationService _setConfirmationService;
        private readonly IFatouratiSetAnnulationService _setAnnulationService;
        

        public FatouratiApiClient(
            IFatouratiConnection connection,
            IFatouratiGetImpayesService getImpayesService,
            IFatouratiSetConfirmationService setConfirmationService,
            IFatouratiSetAnnulationService setAnnulationService)
        {
            _connection = connection;
            _getImpayesService = getImpayesService;
            _setConfirmationService = setConfirmationService;
            _setAnnulationService = setAnnulationService;
        }

        public Task<GetImpayesResponse> GetPaymentDetailsAsync(GetImpayesRequest request, int? timeoutSeconds = null)
                => _getImpayesService.ExecuteAsync(request, timeoutSeconds);

        public Task<SetAnnulationResponse> SetAnnulationAsync(SetAnnulationRequest request, int? timeoutSeconds = null)
                => _setAnnulationService.ExecuteAsync(request, timeoutSeconds);

        public Task<SetConfirmationResponse> SetConfirmationAsync(SetConfirmationRequest request, int? timeoutSeconds = null)
                => _setConfirmationService.ExecuteAsync(request, timeoutSeconds);


    }
}