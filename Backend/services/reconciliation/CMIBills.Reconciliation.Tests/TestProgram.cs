using CMIBills.Reconciliation.Tests;
using Microsoft.AspNetCore.Builder;
using Volo.Abp.AspNetCore.TestBase;

var builder = WebApplication.CreateBuilder();
builder.Environment.ContentRootPath = GetWebProjectContentRootPathHelper.Get("CMIBills.Reconciliation.csproj"); 
await builder.RunAbpModuleAsync<ReconciliationTestsModule>(applicationName: "CMIBills.Reconciliation");

public partial class TestProgram
{
}
