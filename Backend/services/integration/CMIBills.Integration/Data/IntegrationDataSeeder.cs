using Volo.Abp.DependencyInjection;

namespace CMIBills.Integration.Data;

public class IntegrationDataSeeder : ITransientDependency
{
    private readonly ILogger<IntegrationDataSeeder> _logger;

    public IntegrationDataSeeder(
        ILogger<IntegrationDataSeeder> logger)
    {
        _logger = logger;
    }

    public async Task SeedAsync(Guid? tenantId = null)
    {
        _logger.LogInformation("Seeding data...");
        
        //...
    }
}