using AutoMapper.Internal.Mappers;
using CMIBills.Payment;
using CMIBills.Payment.Data.TimeoutConfigs;
using CMIBills.Payment.Enums.Actors;
using CMIBills.Payment.Services.Dtos.TimeoutConfigs;
using Microsoft.Extensions.Caching.Distributed;
using Volo.Abp;
using Volo.Abp.Caching;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;
using Volo.Abp.ObjectMapping;

namespace CMIBills.Payment.Entities.TimeoutConfigs
{
    public class TimeoutConfigManager : DomainService
    {
        private readonly ITimeoutConfigRepository _repository;
        private readonly IDistributedCache<TimeoutConfigCacheItem> _cache;
        private readonly Volo.Abp.ObjectMapping.IObjectMapper _objectMapper;

        public TimeoutConfigManager(
            ITimeoutConfigRepository repository,
            IDistributedCache<TimeoutConfigCacheItem> cache,
            Volo.Abp.ObjectMapping.IObjectMapper objectMapper)
        {
            _repository = repository;
            _cache = cache;
            _objectMapper = objectMapper;
        }

        public virtual async Task<TimeoutConfig> ResolveAsync(ActorType? actorType, Guid? actorId)
        {
            if (actorType.HasValue && actorId.HasValue)
            {
                var config = await GetCachedAsync(actorType, actorId);
                if (config != null) return config;
            }

            if (actorType.HasValue)
            {
                var config = await GetCachedAsync(actorType, null);
                if (config != null) return config;
            }

            return await GetDefaultAsync();
        }

        public async Task<TimeoutConfig> GetDefaultAsync()
        {
            var cacheKey = "TimeoutConfig:Default";

            var cacheItem = await _cache.GetOrAddAsync(
                cacheKey,
                async () =>
                {
                    var entity = await _repository.FindDefaultAsync()
                        ?? throw new BusinessException(
                            code: PaymentErrorCodes.TIMEOUT_CONFIG_DEFAULT_NOT_FOUND,
                            message: "Default timeout configuration not found");

                    if (!entity.IsEnabled)
                        throw new BusinessException(
                            code: PaymentErrorCodes.TIMEOUT_CONFIG_DEFAULT_DISABLED,
                            message: "Default timeout configuration is disabled");

                    return _objectMapper.Map<TimeoutConfig, TimeoutConfigCacheItem>(entity);
                },
                () => new Microsoft.Extensions.Caching.Distributed.DistributedCacheEntryOptions
                {
                    // TTL backstop: this cache previously had NO expiry (absexp=-1) and relied ENTIRELY on
                    // write-path invalidation — a single missed invalidation would be stale forever.
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(30)
                });

            return _objectMapper.Map<TimeoutConfigCacheItem, TimeoutConfig>(cacheItem);
        }

        private async Task<TimeoutConfig?> GetCachedAsync(ActorType? actorType, Guid? actorId)
        {
            var key = actorId.HasValue
                ? $"TimeoutConfig:{actorType}:{actorId}"
                : $"TimeoutConfig:{actorType}";

            var cacheItem = await _cache.GetOrAddAsync(
                key,
                async () =>
                {
                    var entity = actorId.HasValue
                        ? await _repository.FindByActorAsync(actorType, actorId.Value)
                        : await _repository.FindByActorTypeAsync(actorType);

                    if (entity == null || !entity.IsEnabled)
                        return null;

                    return _objectMapper.Map<TimeoutConfig, TimeoutConfigCacheItem>(entity);
                },
                () => new Microsoft.Extensions.Caching.Distributed.DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(30)
                });

            return cacheItem == null
                ? null
                : _objectMapper.Map<TimeoutConfigCacheItem, TimeoutConfig>(cacheItem);
        }

        public async Task InvalidateAsync(ActorType? actorType, Guid? actorId)
        {
            if (actorType.HasValue)
            {
                await _cache.RemoveAsync(
                    actorId.HasValue
                        ? $"TimeoutConfig:{actorType}:{actorId}"
                        : $"TimeoutConfig:{actorType}");
            }

            await _cache.RemoveAsync("TimeoutConfig:Default");
        }


        public async Task CheckCodeUniqueAsync(string code, Guid? id)
        {
            if (await _repository.CodeExistsAsync(code, id))
            {
                throw new BusinessException(
                    code: PaymentErrorCodes.TIMEOUT_CONFIG_CODE_ALREADY_EXISTS,
                    message: $"Timeout config with code '{code}' already exists")
                    .WithData("Code", code);
            }
        }

        public async Task CheckDefaultRulesAsync(bool isDefault, Guid? currentId = null)
        {
            if (isDefault && await _repository.DefaultExistsAsync())
            {
                throw new BusinessException(
                    code: PaymentErrorCodes.TIMEOUT_CONFIG_DEFAULT_ALREADY_EXISTS,
                    message: "A default timeout config already exists");
            }
        }

        public async Task CheckDeleteAsync(TimeoutConfig entity)
        {
            if (entity.IsDefault &&
                await _repository.CountAsync(x => x.IsDefault) <= 1)
            {
                throw new BusinessException(
                    code: PaymentErrorCodes.TIMEOUT_CONFIG_CANNOT_DELETE_LAST_DEFAULT,
                    message: "Cannot delete the last default timeout configuration");
            }
        }
        
    }
}