using Volo.Abp.DependencyInjection;

namespace CMIBills.ThemeManagement.Data;

public class ThemeManagementDataSeeder : ITransientDependency
{
    private readonly ILogger<ThemeManagementDataSeeder> _logger;

    public ThemeManagementDataSeeder(
        ILogger<ThemeManagementDataSeeder> logger)
    {
        _logger = logger;
    }

    public async Task SeedAsync(Guid? tenantId = null)
    {
        _logger.LogInformation("Seeding data...");
        
        //...
    }
}
