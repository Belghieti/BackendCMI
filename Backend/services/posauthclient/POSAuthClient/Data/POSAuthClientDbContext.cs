using Microsoft.EntityFrameworkCore;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;

namespace POSAuthClient.Data;

[ConnectionStringName(POSAuthClientDbProperties.ConnectionStringName)]
public class POSAuthClientDbContext : AbpDbContext<POSAuthClientDbContext>, IPOSAuthClientDbContext
{
    /* Add DbSet for each Aggregate Root here. Example:
     * public DbSet<Question> Questions { get; set; }
     */

    public POSAuthClientDbContext(DbContextOptions<POSAuthClientDbContext> options)
        : base(options)
    {

    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.ConfigurePOSAuthClient();
    }
}
