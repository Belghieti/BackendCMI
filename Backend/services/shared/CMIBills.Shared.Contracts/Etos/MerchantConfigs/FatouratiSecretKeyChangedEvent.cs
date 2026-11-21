using System;
using Volo.Abp.EventBus;

namespace CMIBills.Shared.Etos.MerchantConfigs
{
    [EventName("MerchantConfig.FatouratiSecretKey.Changed")]
    public class FatouratiSecretKeyChangedEvent
    {
        public Guid Id { get; set; }
        public string AquereurID { get; set; }
        public string TypeCanal { get; set; }
        public string ModeID { get; set; }
        public FatouratiSecretKeyChangeType ChangeType { get; set; }
    }

    public enum FatouratiSecretKeyChangeType
    {
        Created = 0,
        Updated = 1,
        Deleted = 2
    }
}
