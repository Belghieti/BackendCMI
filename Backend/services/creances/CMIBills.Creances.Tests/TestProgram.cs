using CMIBills.Creances.Tests;
using Microsoft.AspNetCore.Builder;
using Volo.Abp.AspNetCore.TestBase;

var builder = WebApplication.CreateBuilder();
builder.Environment.ContentRootPath = GetWebProjectContentRootPathHelper.Get("CMIBills.Creances.csproj"); 
await builder.RunAbpModuleAsync<CreancesTestsModule>(applicationName: "CMIBills.Creances");

public partial class TestProgram
{
}
