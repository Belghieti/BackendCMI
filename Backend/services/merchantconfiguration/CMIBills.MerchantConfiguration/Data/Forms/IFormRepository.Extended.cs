namespace CMIBills.MerchantConfiguration.Forms
{
    public partial interface IFormRepository
    {
        /// <summary>
        /// Gets the active form for a specific bill ID (latest version)
        /// </summary>
        Task<Form> GetFormByBillIdAsync(Guid billId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets all forms (active and inactive) for a specific bill ID
        /// </summary>
        Task<List<Form>> GetFormsByBillIdAsync(Guid billId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Checks if an active form exists for a specific bill
        /// </summary>
        Task<bool> HasFormForBillAsync(Guid billId, CancellationToken cancellationToken = default);
    }
}