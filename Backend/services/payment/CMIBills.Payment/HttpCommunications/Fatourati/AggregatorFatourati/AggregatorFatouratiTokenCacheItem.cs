using Volo.Abp.Caching;

namespace CMIBills.Payment.HttpCommunications.Fatourati.AggregatorFatourati
{
    [CacheName("AggregatorFatouratiToken")]
    public class AggregatorFatouratiTokenCacheItem
    {
        public string AccessToken { get; set; }
        public DateTime Expiry { get; set; }
    }
}
