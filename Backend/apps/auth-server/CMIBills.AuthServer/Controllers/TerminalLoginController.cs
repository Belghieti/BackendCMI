using CMIBills.AuthServer.Services;
using CMIBills.AuthServer.Services.Dtos;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;
using Volo.Abp.AspNetCore.Mvc;


namespace CMIBills.AuthServer.Controllers
{
    [Route("api/auth/tpe")]
    [ApiController]
    [IgnoreAntiforgeryToken]
    public class TerminalLoginController : AbpControllerBase
    {
        private readonly ITerminalLoginAppService _terminalLoginService;

        public TerminalLoginController(ITerminalLoginAppService terminalLoginService)
        {
            _terminalLoginService = terminalLoginService;
        }

        [HttpPost("login")]
        public async Task<TerminalLoginResponseDto> LoginAsync([FromBody] TerminalLoginRequestDto input)
        {
            return await _terminalLoginService.LoginAsync(input);
        }
        [HttpPost("reset-password")]
        public async Task<TerminalResetPasswordResponseDto> ResetPasswordAsync([FromBody] TerminalResetPasswordDto input)
        {
            return await _terminalLoginService.ResetPasswordAsync(input);
        }
    }
}