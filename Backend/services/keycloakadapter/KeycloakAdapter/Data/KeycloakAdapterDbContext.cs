using Microsoft.EntityFrameworkCore;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;

namespace KeycloakAdapter.Data;

[ConnectionStringName(KeycloakAdapterDbProperties.ConnectionStringName)]
public class KeycloakAdapterDbContext : AbpDbContext<KeycloakAdapterDbContext>, IKeycloakAdapterDbContext
{
    /* Add DbSet for each Aggregate Root here. Example:
     * public DbSet<Question> Questions { get; set; }
     */

    public KeycloakAdapterDbContext(DbContextOptions<KeycloakAdapterDbContext> options)
        : base(options)
    {

    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.ConfigureKeycloakAdapter();
    }
}
