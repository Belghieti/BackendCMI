using Volo.Abp.Application.Services;
using Volo.Abp;
using CMIBills.MerchantConfiguration.Services.Fatourati;
using CMIBills.MerchantConfiguration.Services.Fatourati.Dtos;

namespace CMIBills.MerchantConfiguration.HttpCommunications.Fatourati
{
    [RemoteService(IsEnabled = false)]
    public class FatouratiApiClient : ApplicationService, IFatouratiApiClient
    {
        private readonly IFatouratiConnection _connection;
        private readonly IFatouratiGetBillersService _getBillersService;
        private readonly IFatouratiGetBillsService _getBillsService;


        public FatouratiApiClient(
            IFatouratiConnection connection,
            IFatouratiGetBillersService getBillersService,
            IFatouratiGetBillsService getBillsService)
        {
            _connection = connection;
            _getBillersService = getBillersService;
            _getBillsService = getBillsService;
        }

        public Task<GetBillersResponse> GetBillersAsync(GetBillersRequest request)
            => _getBillersService.ExecuteAsync(request);

        public Task<GetBillsResponse> GetBillsAsync(GetBillsRequest request)
            => _getBillsService.ExecuteAsync(request);
    }
}
