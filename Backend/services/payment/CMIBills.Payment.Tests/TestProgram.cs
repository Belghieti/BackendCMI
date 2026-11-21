using CMIBills.Payment.Tests;
using Microsoft.AspNetCore.Builder;
using Volo.Abp.AspNetCore.TestBase;

var builder = WebApplication.CreateBuilder();
builder.Environment.ContentRootPath = GetWebProjectContentRootPathHelper.Get("CMIBills.Payment.csproj"); 
await builder.RunAbpModuleAsync<PaymentTestsModule>(applicationName: "CMIBills.Payment");

public partial class TestProgram
{
}
