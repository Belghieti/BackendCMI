using Microsoft.AspNetCore.Mvc;
using Volo.Abp;
using Volo.Abp.AspNetCore.Mvc;

namespace CMIBills.IdentityService.Controllers;

[Route("api/identity/demo")]
[Area("identity")]
[RemoteService(Name = "IdentityService")]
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
}