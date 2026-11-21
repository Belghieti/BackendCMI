using CMIBills.FileManagementService.Tests;
using Microsoft.AspNetCore.Builder;
using Volo.Abp.AspNetCore.TestBase;

var builder = WebApplication.CreateBuilder();
builder.Environment.ContentRootPath = GetWebProjectContentRootPathHelper.Get("CMIBills.FileManagementService.csproj"); 
await builder.RunAbpModuleAsync<FileManagementServiceTestsModule>(applicationName: "CMIBills.FileManagementService");

public partial class TestProgram
{
}
