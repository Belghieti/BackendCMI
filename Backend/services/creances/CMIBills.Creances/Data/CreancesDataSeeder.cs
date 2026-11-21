using Volo.Abp.DependencyInjection;

namespace CMIBills.Creances.Data;

public class CreancesDataSeeder : ITransientDependency
{
    private readonly ILogger<CreancesDataSeeder> _logger;

    public CreancesDataSeeder(
        ILogger<CreancesDataSeeder> logger)
    {
        _logger = logger;
    }

    public async Task SeedAsync(Guid? tenantId = null)
    {
        _logger.LogInformation("Seeding data...");
        
        //...
    }
}