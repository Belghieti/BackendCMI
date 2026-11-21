using CMIBills.MerchantConfiguration.HttpCommunications.Fatourati.Helpers;
using CMIBills.MerchantConfiguration.Services.Fatourati;
using CMIBills.MerchantConfiguration.Services.Fatourati.Dtos;
using CMIBills.MerchantConfiguration.Localization;
using Microsoft.Extensions.Localization;
using Volo.Abp;
using Volo.Abp.Application.Services;

namespace CMIBills.MerchantConfiguration.HttpCommunications.Fatourati.Billers
{
    [RemoteService(IsEnabled = false)]
    public class FatouratiGetBillersService : ApplicationService, IFatouratiGetBillersService
    {
        private readonly IFatouratiConnection _connection;
        private readonly IFatouratiEnvelopeBuilder _envelopes;
        private readonly IFatouratiParser _parser;
        private readonly IFatouratiMacHelper _macHelper;
        private readonly IConfiguration _config;
        private readonly ILogger<FatouratiGetBillersService> _logger;
        private readonly IStringLocalizer<MerchantConfigurationResource> _localizer;

        public FatouratiGetBillersService(
            IFatouratiConnection connection,
            IFatouratiEnvelopeBuilder envelopes,
            IFatouratiParser parser,
            IFatouratiMacHelper macHelper,
            IConfiguration config,
            ILogger<FatouratiGetBillersService> logger,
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

        public async Task<GetBillersResponse> ExecuteAsync(GetBillersRequest request)
        {
            request.MAC = await _macHelper.GenerateForGetBillersAsync(request);

            if (_config.GetValue<bool>("RemoteServices:FatouratiService:IsMockEnabled"))
            {
                int nbreCreanciers = _config.GetValue<int?>("RemoteServices:FatouratiService:NbreCreanciers") ?? 1;
                return FatouratiMocks.GetBillersMock(request, nbreCreanciers);
            }
            
            var soap = _envelopes.BuildGetBillers(request);
            _logger.LogInformation(_localizer["Log:Http:SoapRequest"], "GetBillers", soap);
            
            var responseXml = await _connection.PostSoapAsync(soap, "GetBillers");
            
            return _parser.ParseGetBillers(responseXml);
        }
    }
}
