using CMIBills.Payment.Entities.TimeoutConfigs;
using CMIBills.Payment.Enums.Actors;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace CMIBills.Payment.Data.TimeoutConfigs
{
    public class EfCoreTimeoutConfigRepository
         : EfCoreRepository<PaymentDbContext, TimeoutConfig, Guid>, ITimeoutConfigRepository
    {
        public EfCoreTimeoutConfigRepository(
            IDbContextProvider<PaymentDbContext> dbContextProvider
        ) : base(dbContextProvider)
        {
        }

        public async Task<TimeoutConfig?> FindByActorAsync(
            ActorType? actorType,
            Guid? actorId,
            CancellationToken cancellationToken = default
        )
        {
            var dbSet = await GetDbSetAsync();
            return await dbSet
                .Where(x => x.ActorType == actorType && x.ActorId == actorId)
                .FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<TimeoutConfig?> FindByActorTypeAsync(
            ActorType? actorType,
            CancellationToken cancellationToken = default
        )
        {
            var dbSet = await GetDbSetAsync();
            return await dbSet
                .Where(x => x.ActorType == actorType && x.ActorId == null)
                .FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<TimeoutConfig?> FindDefaultAsync(
            CancellationToken cancellationToken = default
        )
        {
            var dbSet = await GetDbSetAsync();
            return await dbSet
                .Where(x => x.IsDefault)
                .FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<bool> DefaultExistsAsync(
            CancellationToken cancellationToken = default
        )
        {
            var dbSet = await GetDbSetAsync();
            return await dbSet.AnyAsync(x => x.IsDefault, cancellationToken);
        }

        public async Task<bool> CodeExistsAsync(
        string code,
        Guid? excludedId,
        CancellationToken cancellationToken = default)
        {
            var dbSet = await GetDbSetAsync();

            return await dbSet
                .AsNoTracking()
                .AnyAsync(
                    x => x.Code == code && x.Id != excludedId,
                    cancellationToken);
        }
    }
}
