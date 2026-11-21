namespace CMIBills.MerchantConfiguration.ActorRelations
{
    public partial interface IActorRelationsAppService
    {
        //Write your custom code here...

        Task<bool> VerifyTerminalBelongsToPdvAsync(
            string terminalCode,
            string pdvCode,
            CancellationToken cancellationToken = default);

        Task<bool> VerifyTerminalBelongsToAllPdvsAsync(
            string terminalCode,
            IReadOnlyList<string> pdvCodes,
            CancellationToken cancellationToken = default);
    }
}