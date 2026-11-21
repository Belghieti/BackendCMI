using CMIBills.Payment.PaymentMethods;

namespace CMIBills.Payment.ActorPaymentMethods
{
    public partial interface IActorPaymentMethodsAppService
    {
        //Write your custom code here...

        Task<List<PaymentMethodDto>> GetEnabledMethodsByActorIdAsync(Guid actorId);
    }
}