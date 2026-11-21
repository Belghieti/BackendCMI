using CMIBills.Payment.HttpCommunications.Fatourati.Confirmation;
using CMIBills.Payment.HttpCommunications.Fatourati.Helpers;
using CMIBills.Payment.Services.Dtos.HttpCommunications.Fatourati;
using CMIBills.Payment.Services.FatouratiApiClients;
using CMIBills.Payment.Localization;
using Microsoft.Extensions.Localization;
using Volo.Abp;
using Volo.Abp.Application.Services;

namespace CMIBills.Payment.HttpCommunications.Fatourati.Annulation
{
    [RemoteService(IsEnabled = false)]
    public class FatouratiSetAnnulationService : ApplicationService, IFatouratiSetAnnulationService
    {
        private readonly IFatouratiConnection _connection;
        private readonly IFatouratiEnvelopeBuilder _envelopes;
        private readonly IFatouratiParser _parser;
        private readonly IFatouratiMacHelper _macHelper;
        private readonly IConfiguration _config;
        private readonly ILogger<FatouratiSetAnnulationService> _logger;
        private readonly IStringLocalizer<PaymentResource> _localizer;

        public FatouratiSetAnnulationService(
            IFatouratiConnection connection,
            IFatouratiEnvelopeBuilder envelopes,
            IFatouratiParser parser,
            IFatouratiMacHelper macHelper,
            IConfiguration config,
            ILogger<FatouratiSetAnnulationService> logger,
            IStringLocalizer<PaymentResource> localizer)
        {
            _connection = connection;
            _envelopes = envelopes;
            _parser = parser;
            _macHelper = macHelper;
            _config = config;
            _logger = logger;
            _localizer = localizer;
        }

        public async Task<SetAnnulationResponse> ExecuteAsync(SetAnnulationRequest request, int? timeoutSeconds = null)
        {
            request.MAC = await _macHelper.GenerateForSetAnnulationAsync(request);

            if (_config.GetValue<bool>("RemoteServices:FatouratiService:IsMockEnabled"))
                return FatouratiMocks.SetAnnulationMock(request);

            var soap = _envelopes.BuildSetAnnulation(request);

            _logger.LogInformation(_localizer["Log:Http:SoapRequest"], "SetAnnulation", soap);

            var responseXml = await _connection.PostSoapAsync(soap, timeoutSeconds);
            
            _logger.LogInformation(_localizer["Log:Http:SoapResponse"], "SetAnnulation", responseXml);
            
            return _parser.ParseSetAnnulation(responseXml);
        }
    }
}
