using CMIBills.MerchantConfiguration.HttpCommunications.Fatourati.Helpers;
using CMIBills.MerchantConfiguration.Services.Fatourati.Dtos;
using CMIBills.MerchantConfiguration.Services.Fatourati;
using CMIBills.MerchantConfiguration.Localization;
using Microsoft.Extensions.Localization;
using Volo.Abp.Application.Services;
using Volo.Abp;

namespace CMIBills.MerchantConfiguration.HttpCommunications.Fatourati.Forms
{
    [RemoteService(IsEnabled = false)]
    public class FatouratiGetFormsService : ApplicationService, IFatouratiGetFormsService
    {
        private readonly IFatouratiConnection _connection;
        private readonly IFatouratiEnvelopeBuilder _envelopes;
        private readonly IFatouratiParser _parser;
        private readonly IFatouratiMacHelper _macHelper;
        private readonly IConfiguration _config;
        private readonly ILogger<FatouratiGetFormsService> _logger;
        private readonly IStringLocalizer<MerchantConfigurationResource> _localizer;

        public FatouratiGetFormsService(
            IFatouratiConnection connection,
            IFatouratiEnvelopeBuilder envelopes,
            IFatouratiParser parser,
            IFatouratiMacHelper macHelper,
            IConfiguration config,
            ILogger<FatouratiGetFormsService> logger,
            IStringLocalizer<MerchantConfigurationResource> localizer)
        {
            _connection = connection;
            _envelopes = envelopes;
            _parser = parser;
            _macHelper = macHelper;
            _config = config;
            _logger = logger;
            _localizer = localizer;
        }

        public async Task<GetFormsResponse> ExecuteAsync(GetFormsRequest request)
        {
            request.MAC = await _macHelper.GenerateForGetFormsAsync(request);

            if (_config.GetValue<bool>("RemoteServices:FatouratiService:IsMockEnabled"))
                return FatouratiMocks.GetFormsMock(request);

            var soap = _envelopes.BuildGetForms(request);
            _logger.LogInformation(_localizer["Log:Http:SoapRequest"], "GetForms", soap);
            
            var responseXml = await _connection.PostSoapAsync(soap, "GetForms");
            
            return _parser.ParseGetForms(responseXml);
        }
    }
}
