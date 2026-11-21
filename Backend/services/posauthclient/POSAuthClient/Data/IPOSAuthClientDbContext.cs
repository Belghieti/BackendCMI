using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;

namespace POSAuthClient.Data;

[ConnectionStringName(POSAuthClientDbProperties.ConnectionStringName)]
public interface IPOSAuthClientDbContext : IEfCoreDbContext
{
    /* Add DbSet for each Aggregate Root here. Example:
     * DbSet<Question> Questions { get; }
     */
}
