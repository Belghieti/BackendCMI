using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;
using Volo.Abp.AspNetCore.Mvc;

namespace CMIBills.POSAuthentication.Controllers;

[Route("api/p-oSAuthentication/demo")]
[Area(POSAuthenticationRemoteServiceConsts.ModuleName)]
[RemoteService(Name = POSAuthenticationRemoteServiceConsts.RemoteServiceName)]
public class DemoController : AbpController
{
    // F-50: anonymous demo/hello removed (de-exposed). Authorized variant kept below.
    
    [HttpGet]
    [Route("hello-authorized")]
    [Authorize]
    public async Task<string> HelloWorldAuthorized()
    {
        return await Task.FromResult("Hello World (Authorized)!");
    }
}