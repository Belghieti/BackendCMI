namespace CMIBills.MerchantConfiguration.PointsOfServices
{
    public class PointsOfServiceUpdateDto : PointsOfServiceUpdateDtoBase
    {
        //Write your custom code here...

        public string? BillGroupId { get; set; }

        // See PointsOfServiceCreateDto: print settings ride the WithActor update DTO, the back-office
        // path. This low-level update deliberately does not carry them.
    }
}