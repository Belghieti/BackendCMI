using Volo.Abp.Caching;

namespace CMIBills.MerchantConfiguration.FatouratiSystemKeys
{
    /// <summary>
    /// Distributed cache item holding the ENCRYPTED Fatourati secret key blob.
    /// Both Payment and MerchantConfiguration services share the same
    /// <c>[CacheName]</c> + KeyPrefix ("CMIBills:"), so they reuse a single
    /// Redis entry per triplet — once any service warms it, others get a hit.
    /// Final Redis key format: <c>CMIBills:c:FatouratiSecretKey,k:{aquereur}|{typeCanal}|{modeID}</c>
    /// </summary>
    [CacheName("FatouratiSecretKey")]
    public class FatouratiSecretKeyCacheItem
    {
        public string EncryptedSecretKey { get; set; } = null!;
    }
}
