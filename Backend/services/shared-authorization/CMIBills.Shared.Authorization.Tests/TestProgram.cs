using CMIBills.Shared.Authorization.Tests;
using Microsoft.AspNetCore.Builder;
using Volo.Abp.AspNetCore.TestBase;

var builder = WebApplication.CreateBuilder();
builder.Environment.ContentRootPath = GetWebProjectContentRootPathHelper.Get("CMIBills.Shared.Authorization.csproj"); 
await builder.RunAbpModuleAsync<AuthorizationTestsModule>(applicationName: "CMIBills.Shared.Authorization");

public partial class TestProgram
{
}
