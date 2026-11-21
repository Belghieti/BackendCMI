namespace CMIBills.MerchantConfiguration.Bills
{
    public partial interface IBillRepository
    {
        Task<List<Bill>> GetBillsByBillerIdsAsync(
            IEnumerable<Guid> billerIds,
            CancellationToken cancellationToken = default);

        Task<IQueryable<Bill>> GetBillsByBillerIdsQueryableAsync(
            IEnumerable<Guid> billerIds);

        // W3 list-scoping overloads: identical to the generated GetListAsync/GetCountAsync but with a leading
        // billerScope that narrows to BillerId ∈ billerScope (a Bill is accessible iff its biller is accessible
        // to the caller). billerScope has NO default value so these never collide with the generated overloads.
        Task<List<Bill>> GetListAsync(
            IReadOnlyCollection<Guid> billerScope,
            string? filterText = null,
            Guid? billerId = null,
            string? reference = null,
            string? externalReference = null,
            string? name = null,
            string? description = null,
            string? category = null,
            string? currency = null,
            string? priority = null,
            string? status = null,
            string? ftouratiId = null,
            DateTime? syncDateMin = null,
            DateTime? syncDateMax = null,
            bool? isActive = null,
            string? notes = null,
            string? sorting = null,
            int maxResultCount = int.MaxValue,
            int skipCount = 0,
            CancellationToken cancellationToken = default);

        Task<long> GetCountAsync(
            IReadOnlyCollection<Guid> billerScope,
            string? filterText = null,
            Guid? billerId = null,
            string? reference = null,
            string? externalReference = null,
            string? name = null,
            string? description = null,
            string? category = null,
            string? currency = null,
            string? priority = null,
            string? status = null,
            string? ftouratiId = null,
            DateTime? syncDateMin = null,
            DateTime? syncDateMax = null,
            bool? isActive = null,
            string? notes = null,
            CancellationToken cancellationToken = default);
    }
}