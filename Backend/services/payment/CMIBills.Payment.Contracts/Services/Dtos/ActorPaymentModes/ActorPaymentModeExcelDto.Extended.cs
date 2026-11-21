using CMIBills.Payment.Enums.Authorization;
namespace CMIBills.Payment.ActorPaymentModes
{
    public class ActorPaymentModeExcelDto : ActorPaymentModeExcelDtoBase
    {
        // The conditional-auth requirement is on the main ActorPaymentModeDto but was missing from the
        // Excel export, so the admin .xlsx dropped the column that says whether a (PDV x mode) needs
        // user auth, terminal auth, both, or neither. Added here; AutoMapped by name from the entity.
        public PaymentAuthRequirement? AuthRequirement { get; set; }
    }
}
