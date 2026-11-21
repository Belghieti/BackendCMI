using Volo.Abp.Caching;

namespace CMIBills.Payment.HttpCommunications.Fatourati.AggregatorMerchant
{
    [CacheName("AggregatorMerchantToken")]
    public class AggregatorMerchantTokenCacheItem
    {
        public string AccessToken { get; set; }
        public DateTime Expiry { get; set; }
    }
}
