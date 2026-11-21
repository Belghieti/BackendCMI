using CMIBills.Integration.Tests;
using Microsoft.AspNetCore.Builder;
using Volo.Abp.AspNetCore.TestBase;

var builder = WebApplication.CreateBuilder();
builder.Environment.ContentRootPath = GetWebProjectContentRootPathHelper.Get("CMIBills.Integration.csproj"); 
await builder.RunAbpModuleAsync<IntegrationTestsModule>(applicationName: "CMIBills.Integration");

public partial class TestProgram
{
}
