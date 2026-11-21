namespace CMIBills.MerchantConfiguration.Operators
{
    public partial interface IOperatorRepository
    {
        // W3 list-scoping overloads: identical to the generated GetListAsync/GetCountAsync but with a leading
        // actorScope. When actorScope is non-null the query is narrowed to ActorId ∈ actorScope (SQL IN, pushed
        // down — no in-memory paging); a null actorScope applies no scope (equivalent to the base overload).
        // actorScope has NO default value so these never collide with the generated overloads at a call site.
        Task<List<Operator>> GetListAsync(
            IReadOnlyCollection<Guid>? actorScope,
            string? filterText = null,
            Guid? actorId = null,
            string? contactEmail = null,
            string? contactPhone = null,
            Guid? operatorTypeId = null,
            string? governmentLicense = null,
            string? regulatoryBody = null,
            string? operatingLicense = null,
            DateTime? licenseExpiryDateMin = null,
            DateTime? licenseExpiryDateMax = null,
            string? companySize = null,
            string? industry = null,
            string? website = null,
            int? employeeCountMin = null,
            int? employeeCountMax = null,
            Guid? parentCompanyId = null,
            string? merchantCode = null,
            string? sorting = null,
            int maxResultCount = int.MaxValue,
            int skipCount = 0,
            CancellationToken cancellationToken = default);

        Task<long> GetCountAsync(
            IReadOnlyCollection<Guid>? actorScope,
            string? filterText = null,
            Guid? actorId = null,
            string? contactEmail = null,
            string? contactPhone = null,
            Guid? operatorTypeId = null,
            string? governmentLicense = null,
            string? regulatoryBody = null,
            string? operatingLicense = null,
            DateTime? licenseExpiryDateMin = null,
            DateTime? licenseExpiryDateMax = null,
            string? companySize = null,
            string? industry = null,
            string? website = null,
            int? employeeCountMin = null,
            int? employeeCountMax = null,
            Guid? parentCompanyId = null,
            string? merchantCode = null,
            CancellationToken cancellationToken = default);
    }
}
