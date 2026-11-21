using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;

namespace CMIBills.Shared.Authorization.Data;

[ConnectionStringName(AuthorizationDbProperties.ConnectionStringName)]
public interface IAuthorizationDbContext : IEfCoreDbContext
{
    /* Add DbSet for each Aggregate Root here. Example:
     * DbSet<Question> Questions { get; }
     */
}
