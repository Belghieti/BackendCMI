using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;

namespace KeycloakAdapter.Data;

[ConnectionStringName(KeycloakAdapterDbProperties.ConnectionStringName)]
public interface IKeycloakAdapterDbContext : IEfCoreDbContext
{
    /* Add DbSet for each Aggregate Root here. Example:
     * DbSet<Question> Questions { get; }
     */
}
