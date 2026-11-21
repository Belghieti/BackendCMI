using CMIBills.Payment.Enums.Authorization;
using Volo.Abp.Caching;

namespace CMIBills.Payment.Services.Authorization
{
    /// <summary>
    /// Distributed (Redis) cache item for a resolved (PDV × mode) authentication requirement.
    /// <see cref="IsConfigured"/> is false when no actor in the chain configures a requirement,
    /// so that the "not configured → legacy fallback" outcome is itself cached (a null result
    /// cannot be cached directly by ABP's GetOrAddAsync).
    /// </summary>
    [CacheName("PaymentAuthRequirement")]
    public class AuthRequirementCacheItem
    {
        public bool IsConfigured { get; set; }

        public PaymentAuthRequirement Requirement { get; set; }
    }
}
