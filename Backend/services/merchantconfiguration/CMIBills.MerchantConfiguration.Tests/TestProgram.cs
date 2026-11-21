using CMIBills.MerchantConfiguration.Tests;
using Microsoft.AspNetCore.Builder;
using Volo.Abp.AspNetCore.TestBase;

var builder = WebApplication.CreateBuilder();
builder.Environment.ContentRootPath = GetWebProjectContentRootPathHelper.Get("CMIBills.MerchantConfiguration.csproj"); 
await builder.RunAbpModuleAsync<MerchantConfigurationTestsModule>(applicationName: "CMIBills.MerchantConfiguration");

public partial class TestProgram
{
}
