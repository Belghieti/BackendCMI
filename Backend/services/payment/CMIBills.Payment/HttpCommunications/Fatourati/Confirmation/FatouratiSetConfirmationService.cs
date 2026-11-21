using CMIBills.Payment.HttpCommunications.Fatourati.Helpers;
using CMIBills.Payment.HttpCommunications.Fatourati.Impayes;
using CMIBills.Payment.Services.Dtos.HttpCommunications.Fatourati;
using CMIBills.Payment.Services.FatouratiApiClients;
using CMIBills.Payment.Localization;
using Microsoft.Extensions.Localization;
using Volo.Abp;
using Volo.Abp.Application.Services;

namespace CMIBills.Payment.HttpCommunications.Fatourati.Confirmation
{
    [RemoteService(IsEnabled = false)]
    public class FatouratiSetConfirmationService : ApplicationService, IFatouratiSetConfirmationService
    {
        private readonly IFatouratiConnection _connection;
        private readonly IFatouratiEnvelopeBuilder _envelopes;
        private readonly IFatouratiParser _parser;
        private readonly IFatouratiMacHelper _macHelper;
        private readonly IConfiguration _config;
        private readonly ILogger<FatouratiSetConfirmationService> _logger;
        private readonly IStringLocalizer<PaymentResource> _localizer;

        public FatouratiSetConfirmationService(
            IFatouratiConnection connection,
            IFatouratiEnvelopeBuilder envelopes,
            IFatouratiParser parser,
            IFatouratiMacHelper macHelper,
            IConfiguration config,
            ILogger<FatouratiSetConfirmationService> logger,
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

        public async Task<SetConfirmationResponse> ExecuteAsync(SetConfirmationRequest request, int? timeoutSeconds = null)
        {
            request.MAC = await _macHelper.GenerateForSetConfirmationAsync(request);

            if (_config.GetValue<bool>("RemoteServices:FatouratiService:IsMockEnabled"))
                return FatouratiMocks.SetConfirmationMock(request);

            var soap = _envelopes.BuildSetConfirmation(request);

            _logger.LogInformation(_localizer["Log:Http:SoapRequest"], "SetConfirmation", soap);

            var responseXml = await _connection.PostSoapAsync(soap, timeoutSeconds);
            
            _logger.LogInformation(_localizer["Log:Http:SoapResponse"], "SetConfirmation", responseXml);
            
            return _parser.ParseSetConfirmation(responseXml);
        }
    }
}
