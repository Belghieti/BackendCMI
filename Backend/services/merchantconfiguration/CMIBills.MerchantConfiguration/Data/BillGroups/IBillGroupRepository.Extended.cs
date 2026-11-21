namespace CMIBills.MerchantConfiguration.BillGroups
{
    public partial interface IBillGroupRepository
    {
        Task<List<BillGroup>> FindGroupByBillsAsync(List<Guid> billIds);
        Task<bool> GroupExistsByBillsAsync(List<Guid> billIds);
        Task<List<BillGroup>> FindByGroupCodeAsync(string groupCode);

        /// <summary>
        /// Is this bill in this bill group? The ENTITLEMENT question the payment path asks, as
        /// opposed to the catalogue question <see cref="FindByGroupCodeAsync"/> answers.
        /// </summary>
        Task<bool> IsBillInGroupAsync(string groupCode, string billCode, Guid? billId = null);
        Task<bool> GroupExistsAsync(string groupCode);
        Task<List<string>> GetDistinctGroupCodesAsync();
        Task<List<Guid>> GetBillIdsByGroupCodeAsync(string groupCode);
        Task DeleteByGroupCodeAsync(string groupCode);
        Task<Dictionary<string, int>> GetGroupBillCountsAsync();
    }
}