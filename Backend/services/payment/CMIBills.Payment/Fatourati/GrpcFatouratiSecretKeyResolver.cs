using System;
using System.Threading;
using System.Threading.Tasks;
using Grpc.Core;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Volo.Abp.Caching;
using Volo.Abp.DependencyInjection;
using CMIBills.MerchantConfiguration;
using CMIBills.Shared.Fatourati;

namespace CMIBills.Payment.Fatourati
{
    /// <summary>
    /// Resolver used by the Payment service. Calls the MerchantConfiguration
    /// gRPC endpoint to fetch the ENCRYPTED secret key blob, caches it via
    /// ABP's <see cref="IDistributedCache{T}"/> (Redis-backed), and decrypts
    /// it on demand via the shared <see cref="IFatouratiKeyProtector"/>.
    /// </summary>
    public class GrpcFatouratiSecretKeyResolver : IFatouratiSecretKeyResolver, ITransientDependency
    {
        private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(10);

        private readonly MerchantConfigPublic.MerchantConfigPublicClient _client;
        private readonly IFatouratiKeyProtector _protector;
        private readonly IDistributedCache<FatouratiSecretKeyCacheItem> _cache;
        private readonly ILogger<GrpcFatouratiSecretKeyResolver> _logger;

        public GrpcFatouratiSecretKeyResolver(
            MerchantConfigPublic.MerchantConfigPublicClient client,
            IFatouratiKeyProtector protector,
            IDistributedCache<FatouratiSecretKeyCacheItem> cache,
            ILogger<GrpcFatouratiSecretKeyResolver> logger)
        {
            _client = client;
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

            string encrypted;
            try
            {
                var response = await _client.ResolveFatouratiSecretKeyAsync(
                    new ResolveFatouratiSecretKeyRequest
                    {
                        AquereurId = aquereurID,
                        TypeCanal = typeCanal,
                        ModeId = modeID
                    },
                    cancellationToken: cancellationToken);

                encrypted = response.EncryptedSecretKey;
            }
            catch (RpcException rpc) when (rpc.StatusCode == StatusCode.NotFound)
            {
                _logger.LogWarning(
                    "MerchantConfiguration reported no active Fatourati key for ({Aquereur}/{TypeCanal}/{ModeID})",
                    aquereurID, typeCanal, modeID);
                throw new FatouratiKeyNotFoundException(aquereurID, typeCanal, modeID);
            }

            if (string.IsNullOrEmpty(encrypted))
            {
                throw new FatouratiKeyNotFoundException(aquereurID, typeCanal, modeID);
            }

            await _cache.SetAsync(
                cacheKey,
                new FatouratiSecretKeyCacheItem { EncryptedSecretKey = encrypted },
                new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = CacheTtl
                },
                token: cancellationToken);

            _logger.LogDebug(
                "Cached Fatourati encrypted key for triplet ({Aquereur}/{TypeCanal}/{ModeID})",
                aquereurID, typeCanal, modeID);

            return _protector.Unprotect(encrypted);
        }

        public async Task InvalidateAsync(string aquereurID, string typeCanal, string modeID)
        {
            var cacheKey = BuildCacheKey(aquereurID, typeCanal, modeID);
            await _cache.RemoveAsync(cacheKey);
            _logger.LogDebug(
                "Invalidated cache for Fatourati key triplet ({Aquereur}/{TypeCanal}/{ModeID})",
                aquereurID, typeCanal, modeID);
        }

        private static string BuildCacheKey(string aquereurID, string typeCanal, string modeID)
        {
            return aquereurID + "|" + typeCanal + "|" + modeID;
        }
    }
}
