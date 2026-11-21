using CMIBills.SaasService.Tests;
using Microsoft.AspNetCore.Builder;
using Volo.Abp.AspNetCore.TestBase;

var builder = WebApplication.CreateBuilder();
builder.Environment.ContentRootPath = GetWebProjectContentRootPathHelper.Get("CMIBills.SaasService.csproj"); 
await builder.RunAbpModuleAsync<SaasServiceTestsModule>(applicationName: "CMIBills.SaasService");

public partial class TestProgram
{
}
