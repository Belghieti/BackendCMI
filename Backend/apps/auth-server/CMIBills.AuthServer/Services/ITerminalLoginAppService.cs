using CMIBills.AuthServer.Services.Dtos;
using Volo.Abp.DependencyInjection;

namespace CMIBills.AuthServer.Services
{
    public interface ITerminalLoginAppService 
    {
        Task<TerminalLoginResponseDto> LoginAsync(TerminalLoginRequestDto input);
        Task<TerminalResetPasswordResponseDto> ResetPasswordAsync(TerminalResetPasswordDto input);
    }
}
