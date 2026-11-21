using Volo.Abp.Caching;

namespace CMIBills.Payment.HttpCommunications.Fatourati.FatouratiStatus
{
    [CacheName("FatouratiStatusToken")]
    public class FatouratiStatusTokenCacheItem
    {
        public string AccessToken { get; set; }
        public DateTime Expiry { get; set; }
    }
}
