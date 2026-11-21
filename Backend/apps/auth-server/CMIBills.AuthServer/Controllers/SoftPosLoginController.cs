using CMIBills.AuthServer.Services;
using CMIBills.AuthServer.Services.Dtos;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp.AspNetCore.Mvc;

namespace CMIBills.AuthServer.Controllers
{
    [Route("api/auth/softpos")]
    [Area("auth")]
    [ApiController]
    public class SoftPosLoginController : AbpController
    {
        private readonly ISoftPosLoginAppService _softPosLoginAppService;

        public SoftPosLoginController(ISoftPosLoginAppService softPosLoginAppService)
        {
            _softPosLoginAppService = softPosLoginAppService;
        }

        /// <summary>
        /// SoftPOS device login with credentials and device information
        /// </summary>
        /// <param name="input">Login request with user credentials, terminal code, device token, and hardware fingerprint</param>
        [HttpPost("login")]
        public async Task<TerminalLoginResponseDto> Login([FromBody] SoftPosLoginRequestDto input)
        {
            return await _softPosLoginAppService.LoginAsync(input);
        }
    }
}
