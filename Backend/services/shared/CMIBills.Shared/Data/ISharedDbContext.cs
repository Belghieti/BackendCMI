using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;

namespace CMIBills.Shared.Data;

[ConnectionStringName(SharedDbProperties.ConnectionStringName)]
public interface ISharedDbContext : IEfCoreDbContext
{
    /* Add DbSet for each Aggregate Root here. Example:
     * DbSet<Question> Questions { get; }
     */
}
