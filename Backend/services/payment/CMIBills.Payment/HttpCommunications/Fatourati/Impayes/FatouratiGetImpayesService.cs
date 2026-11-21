using CMIBills.Payment.HttpCommunications.Fatourati.Helpers;
using CMIBills.Payment.Services.Dtos.HttpCommunications.Fatourati;
using CMIBills.Payment.Services.FatouratiApiClients;
using CMIBills.Payment.Localization;
using Microsoft.Extensions.Localization;
using Volo.Abp;
using Volo.Abp.Application.Services;

namespace CMIBills.Payment.HttpCommunications.Fatourati.Impayes
{
    [RemoteService(IsEnabled = false)]
    public class FatouratiGetImpayesService : ApplicationService, IFatouratiGetImpayesService
    {
        private readonly IFatouratiConnection _connection;
        private readonly IFatouratiEnvelopeBuilder _envelopes;
        private readonly IFatouratiParser _parser;
        private readonly IFatouratiMacHelper _macHelper;
        private readonly IConfiguration _config;
        private readonly ILogger<FatouratiGetImpayesService> _logger;
        private readonly IStringLocalizer<PaymentResource> _localizer;

        public FatouratiGetImpayesService(
            IFatouratiConnection connection,
            IFatouratiEnvelopeBuilder envelopes,
            IFatouratiParser parser,
            IFatouratiMacHelper macHelper,
            IConfiguration config,
            ILogger<FatouratiGetImpayesService> logger,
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

        public async Task<GetImpayesResponse> ExecuteAsync(GetImpayesRequest request, int? timeoutSeconds = null)
        {
            request.MAC = await _macHelper.GenerateForGetImpayesAsync(request);

            if (_config.GetValue<bool>("RemoteServices:FatouratiService:IsMockEnabled"))
                return FatouratiMocks.GetImpayesMock(request);

            var soap = _envelopes.BuildGetImpayes(request);

            _logger.LogInformation(_localizer["Log:Http:SoapRequest"], "GetImpayes", soap);

            var responseXml = await _connection.PostSoapAsync(soap, timeoutSeconds);
            
            _logger.LogInformation(_localizer["Log:Http:SoapResponse"], "GetImpayes", responseXml);
            
            return _parser.ParseGetImpayes(responseXml);
        }
    }
}
