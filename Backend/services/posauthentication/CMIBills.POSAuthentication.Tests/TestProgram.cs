using CMIBills.POSAuthentication.Tests;
using Microsoft.AspNetCore.Builder;
using Volo.Abp.AspNetCore.TestBase;

var builder = WebApplication.CreateBuilder();
builder.Environment.ContentRootPath = GetWebProjectContentRootPathHelper.Get("CMIBills.POSAuthentication.csproj"); 
await builder.RunAbpModuleAsync<POSAuthenticationTestsModule>(applicationName: "CMIBills.POSAuthentication");

public partial class TestProgram
{
}
