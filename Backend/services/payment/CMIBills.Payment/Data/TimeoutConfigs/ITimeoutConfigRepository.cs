using CMIBills.Payment.Entities.TimeoutConfigs;
using CMIBills.Payment.Enums.Actors;
using Volo.Abp.Domain.Repositories;

namespace CMIBills.Payment.Data.TimeoutConfigs
{
    public interface ITimeoutConfigRepository : IRepository<TimeoutConfig, Guid>
    {   
        Task<TimeoutConfig?> FindByActorAsync(
            ActorType? actorType,
            Guid? actorId,
            CancellationToken cancellationToken = default
        );
        
        Task<TimeoutConfig?> FindByActorTypeAsync(
            ActorType? actorType,
            CancellationToken cancellationToken = default
        );
            
        Task<TimeoutConfig?> FindDefaultAsync(
            CancellationToken cancellationToken = default
        );
        
        Task<bool> DefaultExistsAsync(
            CancellationToken cancellationToken = default
        );

        Task<bool> CodeExistsAsync(
            string code,
            Guid? excludedId,
            CancellationToken cancellationToken = default
        );
    }
}
