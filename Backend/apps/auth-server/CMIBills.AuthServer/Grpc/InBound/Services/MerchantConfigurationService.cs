using CMIBills.AuthServer.Services.Dtos;
using CMIBills.MerchantConfiguration;
using Grpc.Core;
using Volo.Abp;
using Volo.Abp.Application.Services;
using static CMIBills.MerchantConfiguration.MerchantConfigPublic;

namespace CMIBills.AuthServer.Grpc.InBound.Services
{
    [RemoteService(IsEnabled = false)]
    [IntegrationService]
    public class MerchantConfigurationService : ApplicationService
    {
        private readonly MerchantConfigPublicClient _merchantConfigGrpcClient;
        private readonly ILogger<MerchantConfigurationService> _logger;

        public MerchantConfigurationService(
            MerchantConfigPublicClient merchantConfigGrpcClient,
            ILogger<MerchantConfigurationService> logger)
        {
            _merchantConfigGrpcClient = merchantConfigGrpcClient;
            _logger = logger;
        }

        public async Task<GetUserAccessTreeResponse> GetUserAccessTreeAsync(Guid userId, bool includeInactive = false)
        {
            if (userId == Guid.Empty)
            {
                throw new ArgumentException("User ID cannot be empty", nameof(userId));
            }

            try
            {
                _logger.LogInformation("Fetching access tree for User ID: {UserId} (IncludeInactive: {IncludeInactive})",
                    userId, includeInactive);

                var request = new GetUserAccessTreeRequest
                {
                    UserId = userId.ToString(),
                    IncludeInactive = includeInactive
                };

                var response = await _merchantConfigGrpcClient.GetUserAccessTreeAsync(request);

                if (response == null)
                {
                    _logger.LogWarning("Received null response for access tree for User ID: {UserId}", userId);
                    throw new BusinessException("ACCESS_TREE_FETCH_FAILED").WithData("UserId", userId);
                }


                return response;
            }
            catch (RpcException ex)
            {
                _logger.LogError(ex, "gRPC error while fetching access tree for User ID: {UserId}", userId);
                throw new BusinessException("ACCESS_TREE_FETCH_FAILED").WithData("UserId", userId);
            }
        }


        
    }
}
