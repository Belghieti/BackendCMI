using CMIBills.AuthServer.Services.Dtos;
using Volo.Abp.Application.Services;

namespace CMIBills.AuthServer.Services
{
    public interface ISoftPosLoginAppService : IApplicationService
    {
        Task<TerminalLoginResponseDto> LoginAsync(SoftPosLoginRequestDto input);
    }
}
