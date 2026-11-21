using Volo.Abp.DependencyInjection;

namespace CMIBills.POSAuthentication.Data;

public class POSAuthenticationDataSeeder : ITransientDependency
{
    private readonly ILogger<POSAuthenticationDataSeeder> _logger;

    public POSAuthenticationDataSeeder(
        ILogger<POSAuthenticationDataSeeder> logger)
    {
        _logger = logger;
    }

    public async Task SeedAsync(Guid? tenantId = null)
    {
        _logger.LogInformation("Seeding data...");
        
        //...
    }
}