using Volo.Abp.DependencyInjection;

namespace CMIBills.Notification.Data;

public class NotificationDataSeeder : ITransientDependency
{
    private readonly ILogger<NotificationDataSeeder> _logger;

    public NotificationDataSeeder(
        ILogger<NotificationDataSeeder> logger)
    {
        _logger = logger;
    }

    public async Task SeedAsync(Guid? tenantId = null)
    {
        _logger.LogInformation("Seeding data...");
        
        //...
    }
}