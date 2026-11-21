using CMIBills.MerchantConfiguration.Services.Dtos.UserActorAssignments;
using Microsoft.Extensions.Caching.Distributed;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.Caching;

namespace CMIBills.MerchantConfiguration.Services.UserActorAssignments
{
    [RemoteService(isEnabled:false)]
    public class UserAccessTreeCacheService : ApplicationService, IUserAccessTreeCacheService
    {
        private readonly IDistributedCache<UserAccessCacheDto> _cache;
        private readonly IUserAccessTreeCalculator _calculator;

        public UserAccessTreeCacheService(
            IDistributedCache<UserAccessCacheDto> cache,
            IUserAccessTreeCalculator calculator)
        {
            _cache = cache;
            _calculator = calculator;
        }

        public async Task<UserAccessCacheDto> GetAsync(Guid userId, bool includeInactive)
        {
            var key = $"UserAccessTree:{userId}:{includeInactive}";
            var cached = await _cache.GetAsync(key);

            if (cached != null)
                return cached;

            var result = await _calculator.CalculateAsync(userId, includeInactive);

            await _cache.SetAsync(
                key,
                result,
                new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(30)
                });

            return result;
        }

        public Task InvalidateAsync(Guid userId)
        {
            return Task.WhenAll(
                _cache.RemoveAsync($"UserAccessTree:{userId}:True"),
                _cache.RemoveAsync($"UserAccessTree:{userId}:False")
            );
        }
    }
}
