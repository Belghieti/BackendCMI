using Microsoft.AspNetCore.Mvc;
using Volo.Abp;
using Volo.Abp.AspNetCore.Mvc;

namespace CMIBills.LanguageService.Controllers;

[Route("api/language-management/demo")]
[Area("language-management")]
[RemoteService(Name = "LanguageService")]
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