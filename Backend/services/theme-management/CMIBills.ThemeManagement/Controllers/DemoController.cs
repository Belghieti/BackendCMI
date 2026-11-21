using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;
using Volo.Abp.AspNetCore.Mvc;

namespace CMIBills.ThemeManagement.Controllers;

[Route("api/theme/demo")]
[Area(ThemeManagementRemoteServiceConsts.ModuleName)]
[RemoteService(Name = ThemeManagementRemoteServiceConsts.RemoteServiceName)]
public class DemoController : AbpController
{
    // F-61/demo: anonymous demo/hello removed (de-exposed). Authorized variant kept below.
    
    [HttpGet]
    [Route("hello-authorized")]
    [Authorize]
    public async Task<string> HelloWorldAuthorized()
    {
        return await Task.FromResult("Hello World (Authorized)!");
    }
}
