namespace CMIBills.MerchantConfiguration.ActorTypes
{
    public partial interface IActorTypesAppService
    {
        //Write your custom code here...

        Task<ActorTypeDto> GetActorTypeByCodeAsync(string code);
    }
}