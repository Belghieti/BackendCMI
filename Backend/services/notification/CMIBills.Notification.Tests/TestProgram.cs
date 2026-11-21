using CMIBills.Notification.Tests;
using Microsoft.AspNetCore.Builder;
using Volo.Abp.AspNetCore.TestBase;

var builder = WebApplication.CreateBuilder();
builder.Environment.ContentRootPath = GetWebProjectContentRootPathHelper.Get("CMIBills.Notification.csproj"); 
await builder.RunAbpModuleAsync<NotificationTestsModule>(applicationName: "CMIBills.Notification");

public partial class TestProgram
{
}
