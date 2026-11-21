namespace CMIBills.POSAuthentication.Terminals
{
    public partial interface ITerminalRepository
    {
        Task<List<Terminal>> GetListByPdvIdAsync(
            Guid pdvId,
            CancellationToken cancellationToken = default);
    }
}