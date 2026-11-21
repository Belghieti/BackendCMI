using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;
using Volo.Abp.AspNetCore.Mvc;
using Volo.Abp.Users;

namespace CMIBills.Creances.Controllers;

[Route("api/creances/demo")]
[Area(CreancesRemoteServiceConsts.ModuleName)]
[RemoteService(Name = CreancesRemoteServiceConsts.RemoteServiceName)]
public class DemoController : AbpController
{
    [HttpGet]
    [Route("hello")]
    public async Task<string> HelloWorld()
    {
        return await Task.FromResult("Hello World!");
    }
    
    [HttpGet]
    [Route("hello-authorized")]
    [Authorize]
    public async Task<string> HelloWorldAuthorized()
    {
        return await Task.FromResult("Hello World (Authorized)!");
    }

    [Authorize(Roles = "admin")]
    [HttpGet("whoami")]
    public IActionResult WhoAmI([FromServices] ICurrentUser currentUser)
    {
        var user = HttpContext.User;

        var claims = user.Claims.Select(c => new { c.Type, c.Value });

        return Ok(new
        {
            currentUser.Id,
            currentUser.UserName,
            Roles = currentUser.Roles,
            Claims = claims
        });
    }


}