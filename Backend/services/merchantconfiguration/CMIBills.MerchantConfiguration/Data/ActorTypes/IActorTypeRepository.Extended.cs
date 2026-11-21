namespace CMIBills.MerchantConfiguration.ActorTypes
{
    public partial interface IActorTypeRepository
    {
        Task<ActorType> GetByCodeAsync(string code);
    }
}