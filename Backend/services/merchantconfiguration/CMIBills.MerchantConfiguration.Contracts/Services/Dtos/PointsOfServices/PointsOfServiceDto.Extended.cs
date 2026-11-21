using CMIBills.MerchantConfiguration.Enums;

namespace CMIBills.MerchantConfiguration.PointsOfServices
{
    public class PointsOfServiceDto : PointsOfServiceDtoBase
    {
        //Write your custom code here...

        public string? BillGroupId { get; set; }

        // Read side: the values written above round-trip back so the back office can display what it
        // set. AutoMapped from the entity by matching name.
        public ReceiptPrintMode PrintMode { get; set; }

        public string? PrintReceiptTypes { get; set; }

        // Round-trip: the values written through the WithActor DTOs are returned here too, so what the
        // back office set can be read back. AutoMapped from the entity by name.
        public int? AccessTokenTtlMinutes { get; set; }
        public int? RefreshTokenTtlMinutes { get; set; }
        public string? SoftPosMerchantCode { get; set; }
    }
}