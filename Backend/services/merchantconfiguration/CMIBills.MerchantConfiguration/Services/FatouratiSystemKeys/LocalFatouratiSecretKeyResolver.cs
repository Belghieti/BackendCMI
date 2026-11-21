using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Volo.Abp.Caching;
using Volo.Abp.DependencyInjection;
using CMIBills.Shared.Fatourati;

namespace CMIBills.MerchantConfiguration.FatouratiSystemKeys
{
    /// <summary>
    /// In-process resolver used by the MerchantConfiguration service itself.
    /// Reads encrypted keys from <see cref="IFatouratiSystemKeyRepository"/>,
    /// caches the encrypted blob via ABP's <see cref="IDistributedCache{T}"/>
    /// (Redis-backed), and decrypts on demand.
    /// </summary>
    public class LocalFatouratiSecretKeyResolver : IFatouratiSecretKeyResolver, ITransientDependency
    {
        private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(10);

        private readonly IFatouratiSystemKeyRepository _repository;
        private readonly IFatouratiKeyProtector _protector;
        private readonly IDistributedCache<FatouratiSecretKeyCacheItem> _cache;
        private readonly ILogger<LocalFatouratiSecretKeyResolver> _logger;

        public LocalFatouratiSecretKeyResolver(
            IFatouratiSystemKeyRepository repository,
            IFatouratiKeyProtector protector,
            IDistributedCache<FatouratiSecretKeyCacheItem> cache,
            ILogger<LocalFatouratiSecretKeyResolver> logger)
        {
            _repository = repository;
            _protector = protector;
            _cache = cache;
            _logger = logger;
        }

        public async Task<string> ResolveAsync(
            string aquereurID,
            string typeCanal,
            string modeID,
            CancellationToken cancellationToken = default)
        {
            var cacheKey = BuildCacheKey(aquereurID, typeCanal, modeID);

            var cached = await _cache.GetAsync(cacheKey, token: cancellationToken);
            if (cached != null && !string.IsNullOrEmpty(cached.EncryptedSecretKey))
            {
                return _protector.Unprotect(cached.EncryptedSecretKey);
            }

            var entity = await _repository.FindByTripletAsync(aquereurID, typeCanal, modeID, cancellationToken);
            if (entity == null || !entity.IsActive)
            {
                _logger.LogWarning(
                    "Fatourati system key not found or inactive for triplet ({Aquereur}/{TypeCanal}/{ModeID})",
                    aquereurID, typeCanal, modeID);
                throw new FatouratiKeyNotFoundException(aquereurID, typeCanal, modeID);
            }

            await _cache.SetAsync(
                cacheKey,
                new FatouratiSecretKeyCacheItem { EncryptedSecretKey = entity.EncryptedSecretKey },
                new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = CacheTtl
                },
                token: cancellationToken);

            _logger.LogDebug("Cached Fatourati key (encrypted) for triplet ({Aquereur}/{TypeCanal}/{ModeID})",
                aquereurID, typeCanal, modeID);

            return _protector.Unprotect(entity.EncryptedSecretKey);
        }

        public async Task InvalidateAsync(string aquereurID, string typeCanal, string modeID)
        {
            var cacheKey = BuildCacheKey(aquereurID, typeCanal, modeID);
            await _cache.RemoveAsync(cacheKey);
            _logger.LogDebug("Invalidated cache for Fatourati key triplet ({Aquereur}/{TypeCanal}/{ModeID})",
                aquereurID, typeCanal, modeID);
        }

        private static string BuildCacheKey(string aquereurID, string typeCanal, string modeID)
        {
            return aquereurID + "|" + typeCanal + "|" + modeID;
        }
    }
}
