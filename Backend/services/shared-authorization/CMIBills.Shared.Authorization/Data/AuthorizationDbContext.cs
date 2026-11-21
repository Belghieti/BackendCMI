using Microsoft.EntityFrameworkCore;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;

namespace CMIBills.Shared.Authorization.Data;

[ConnectionStringName(AuthorizationDbProperties.ConnectionStringName)]
public class AuthorizationDbContext : AbpDbContext<AuthorizationDbContext>, IAuthorizationDbContext
{
    /* Add DbSet for each Aggregate Root here. Example:
     * public DbSet<Question> Questions { get; set; }
     */

    public AuthorizationDbContext(DbContextOptions<AuthorizationDbContext> options)
        : base(options)
    {

    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.ConfigureAuthorization();
    }
}
