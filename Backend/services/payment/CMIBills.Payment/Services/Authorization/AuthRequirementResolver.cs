using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CMIBills.Payment.ActorPaymentModes;
using CMIBills.Payment.Entities.Payments;
using CMIBills.Payment.Enums.Actors;
using CMIBills.Payment.Enums.Authorization;
using Microsoft.Extensions.Caching.Distributed;
using Volo.Abp.Caching;
using Volo.Abp.DependencyInjection;

namespace CMIBills.Payment.Services.Authorization
{
    /// <summary>
    /// Cached (Redis) resolver for the data-driven auth requirement. Caches the EXPLICIT requirement
    /// PER ACTOR (mirroring the ActorPaymentMode write grain), then applies the Terminal → PDV →
    /// Operator "nearest explicit wins" walk in code — the same hierarchy as payment-mode resolution.
    /// Per-actor caching makes invalidation on backoffice writes exact.
    /// </summary>
    public class AuthRequirementResolver : IAuthRequirementResolver, ITransientDependency
    {
        private static readonly string[] KnownModeCodes =
        {
            PaymentModeCodes.TPE_PUSH,
            PaymentModeCodes.EXTRACTIVE,
            PaymentModeCodes.DECLARATIVE
        };

        private readonly IActorPaymentModeRepository _repository;
        private readonly IDistributedCache<AuthRequirementCacheItem> _cache;

        public AuthRequirementResolver(
            IActorPaymentModeRepository repository,
            IDistributedCache<AuthRequirementCacheItem> cache)
        {
            _repository = repository;
            _cache = cache;
        }

        public async Task<PaymentAuthRequirement?> ResolveAsync(
            ActorType startType,
            Guid? terminalActorId,
            Guid? pdvActorId,
            Guid? operatorActorId,
            string modeCode)
        {
            // Terminal -> PDV -> Operator; nearest actor with an explicit requirement wins.
            foreach (var actorId in BuildHierarchy(startType, terminalActorId, pdvActorId, operatorActorId))
            {
                var explicitRequirement = await GetExplicitCachedAsync(actorId, modeCode);
                if (explicitRequirement.HasValue)
                {
                    return explicitRequirement;
                }
            }

            // Not configured anywhere in the chain -> caller falls back to legacy clientType rules.
            return null;
        }

        public async Task InvalidateAsync(Guid actorId)
        {
            foreach (var code in KnownModeCodes)
            {
                await _cache.RemoveAsync(CacheKey(actorId, code));
            }
        }

        private async Task<PaymentAuthRequirement?> GetExplicitCachedAsync(Guid actorId, string modeCode)
        {
            var item = await _cache.GetOrAddAsync(
                CacheKey(actorId, modeCode),
                async () =>
                {
                    var explicitRequirement = await _repository.FindExplicitAuthRequirementAsync(modeCode, actorId);
                    return new AuthRequirementCacheItem
                    {
                        IsConfigured = explicitRequirement.HasValue,
                        Requirement = explicitRequirement ?? PaymentAuthRequirement.None
                    };
                },
                () => new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(60)
                });

            return item is { IsConfigured: true } ? item.Requirement : null;
        }

        // Mirrors EfCoreActorPaymentModeRepository.ResolveHierarchy so auth resolution walks the
        // exact same chain as payment-mode resolution.
        private static IEnumerable<Guid> BuildHierarchy(
            ActorType startType,
            Guid? terminalActorId,
            Guid? pdvActorId,
            Guid? operatorActorId)
        {
            if (startType == ActorType.Terminal && terminalActorId.HasValue)
                yield return terminalActorId.Value;

            if ((startType == ActorType.Terminal || startType == ActorType.PDV) && pdvActorId.HasValue)
                yield return pdvActorId.Value;

            if (operatorActorId.HasValue)
                yield return operatorActorId.Value;
        }

        private static string CacheKey(Guid actorId, string modeCode) => $"{actorId}:{modeCode}";
    }
}
