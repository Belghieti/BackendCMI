using POSAuthClient.Tests;
using Microsoft.AspNetCore.Builder;
using Volo.Abp.AspNetCore.TestBase;

var builder = WebApplication.CreateBuilder();
builder.Environment.ContentRootPath = GetWebProjectContentRootPathHelper.Get("POSAuthClient.csproj"); 
await builder.RunAbpModuleAsync<POSAuthClientTestsModule>(applicationName: "POSAuthClient");

public partial class TestProgram
{
}
