using Volo.Abp.DependencyInjection;

namespace CMIBills.Reconciliation.Data;

public class ReconciliationDataSeeder : ITransientDependency
{
    private readonly ILogger<ReconciliationDataSeeder> _logger;

    public ReconciliationDataSeeder(
        ILogger<ReconciliationDataSeeder> logger)
    {
        _logger = logger;
    }

    public async Task SeedAsync(Guid? tenantId = null)
    {
        _logger.LogInformation("Seeding data...");
        
        //...
    }
}