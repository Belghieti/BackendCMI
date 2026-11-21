namespace CMIBills.MerchantConfiguration.Services.Dtos.PointsOfServices
{
    public class PointsOfServiceCreateDto : PointsOfServiceCreateDtoBase
    {
        //Write your custom code here...

        public string? BillGroupId { get; set; }

        // Print settings live on the WithActor create/update DTOs, which is the path the back office
        // uses to author a PDV (PDV + its Actor together, parent-operator validated). This low-level
        // create is not that path and deliberately does not carry them - adding them here would need
        // an override that re-declares the base's F-17 [RequireActorAccess] gate, and a field that is
        // accepted-then-dropped is worse than one that is absent.
    }
}