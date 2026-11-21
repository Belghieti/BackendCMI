using CMIBills.MerchantConfiguration.HttpCommunications.Fatourati.Billers;
using CMIBills.MerchantConfiguration.HttpCommunications.Fatourati.Helpers;
using CMIBills.MerchantConfiguration.Services.Fatourati.Dtos;
using CMIBills.MerchantConfiguration.Services.Fatourati;
using CMIBills.MerchantConfiguration.Localization;
using Microsoft.Extensions.Localization;
using Volo.Abp.Application.Services;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;

namespace CMIBills.MerchantConfiguration.HttpCommunications.Fatourati.Bills
{
    [RemoteService(IsEnabled = false)]
    public class FatouratiGetBillsService : ApplicationService, IFatouratiGetBillsService
    {
        private readonly IFatouratiConnection _connection;
        private readonly IFatouratiEnvelopeBuilder _envelopes;
        private readonly IFatouratiParser _parser;
        private readonly IFatouratiMacHelper _macHelper;
        private readonly IConfiguration _config;
        private readonly ILogger<FatouratiGetBillsService> _logger;
        private readonly IStringLocalizer<MerchantConfigurationResource> _localizer;

        public FatouratiGetBillsService(
            IFatouratiConnection connection,
            IFatouratiEnvelopeBuilder envelopes,
            IFatouratiParser parser,
            IFatouratiMacHelper macHelper,
            IConfiguration config,
            ILogger<FatouratiGetBillsService> logger,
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

        public async Task<GetBillsResponse> ExecuteAsync(GetBillsRequest request)
        {
            request.MAC = await _macHelper.GenerateForGetBillsAsync(request);

            if (_config.GetValue<bool>("RemoteServices:FatouratiService:IsMockEnabled"))
            {
                int nbreCreances = _config.GetValue<int?>("RemoteServices:FatouratiService:NbreCreances") ?? 1;
                return FatouratiMocks.GetBillsMock(request, nbreCreances);
            }
            
            var soap = _envelopes.BuildGetBills(request);
            _logger.LogInformation(_localizer["Log:Http:SoapRequest"], "GetBills", soap);
            
            var responseXml = await _connection.PostSoapAsync(soap, "GetBills");
            
            return _parser.ParseGetBills(responseXml);
        }
    }
}

