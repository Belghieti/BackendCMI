using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;
using Volo.Abp.AspNetCore.Mvc;

namespace CMIBills.SaasService.Controllers;

[Route("api/saas/demo")]
[Area("saas")]
[RemoteService(Name = "SaasService")]
public class DemoController : AbpController
{
    private readonly CMIBillsMetrics _cMIBillsMetrics;

    public DemoController(CMIBillsMetrics cMIBillsMetrics)
    {
        _cMIBillsMetrics = cMIBillsMetrics;
    }
    
    [HttpGet]
    [Route("hello")]
    public async Task<string> HelloWorld()
    {
        _cMIBillsMetrics.IncrementHelloCounter();
        return await Task.FromResult("Hello World!");
    }
    
    [HttpGet]
    [Route("hello-authorized")]
    [Authorize]
    public async Task<string> HelloWorldAuthorized()
    {
        return await Task.FromResult("Hello World (Authorized)!");
    }
}