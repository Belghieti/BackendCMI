using Grpc.Core;
using Tpeconfig;

namespace CMIBills.TpeConfiguration.Grpc.OutBound.Services;

public class TpeConfigGrpcService : TpeConfigService.TpeConfigServiceBase
{
    public override Task<GetConfigurationResponse> GetConfiguration(GetConfigurationRequest request, ServerCallContext context)
    {
        return Task.FromResult(new GetConfigurationResponse
        {
            Success = true,
            Message = "Configuration retrieved successfully",
            Configuration = "Default TPE Configuration"
        });
    }

    public override Task<UpdateConfigurationResponse> UpdateConfiguration(UpdateConfigurationRequest request, ServerCallContext context)
    {
        return Task.FromResult(new UpdateConfigurationResponse
        {
            Success = true,
            Message = "Configuration updated successfully"
        });
    }
}