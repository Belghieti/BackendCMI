using CMIBills.MerchantConfiguration.ActorRelations;
using CMIBills.MerchantConfiguration.Services.Dtos.Billers;

namespace CMIBills.MerchantConfiguration.Billers
{
    public partial interface IBillerRepository
    {
        Task<IEnumerable<Guid>> GetBillersByOperatorAsync(
            Guid operatorActorId,
            Func<ActorRelation, bool> relationFilter,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// The Operator actor id(s) a Biller is linked to via the OPERATOR_BILLER ActorRelation — the inverse
        /// of <see cref="GetBillersByOperatorAsync"/>. Used to resolve a biller's owning operator(s) for
        /// access-scoping (billers link to operators through the relation table + a relation-type code,
        /// NOT via a ParentActorId FK).
        /// </summary>
        Task<List<Guid>> GetOperatorActorIdsByBillerAsync(
            Guid billerActorId,
            CancellationToken cancellationToken = default);


        Task<long> GetCountAsync(
            string? filterText = null,
            Guid? actorId = null,
            string? businessType = null,
            string? vatNumber = null,
            string? bankAccountNumber = null,
            string? bankName = null,
            string? iban = null,
            string? swift = null,
            decimal? creditLimitMin = null,
            decimal? creditLimitMax = null,
            int? paymentTermsMin = null,
            int? paymentTermsMax = null,
            DateTime? contractStartDateMin = null,
            DateTime? contractStartDateMax = null,
            DateTime? contractEndDateMin = null,
            DateTime? contractEndDateMax = null,
            decimal? commissionRateMin = null,
            decimal? commissionRateMax = null,
            string? riskLevel = null,
            string? kycStatus = null,
            string? fatouratiId = null,
            Guid? parentActorId = null,
            List<Guid>? actorIds = null, // New parameter for multiple ActorIds
            CancellationToken cancellationToken = default);

        Task<List<Biller>> GetListAsync(
            string? filterText = null,
            Guid? actorId = null,
            string? businessType = null,
            string? vatNumber = null,
            string? bankAccountNumber = null,
            string? bankName = null,
            string? iban = null,
            string? swift = null,
            decimal? creditLimitMin = null,
            decimal? creditLimitMax = null,
            int? paymentTermsMin = null,
            int? paymentTermsMax = null,
            DateTime? contractStartDateMin = null,
            DateTime? contractStartDateMax = null,
            DateTime? contractEndDateMin = null,
            DateTime? contractEndDateMax = null,
            decimal? commissionRateMin = null,
            decimal? commissionRateMax = null,
            string? riskLevel = null,
            string? kycStatus = null,
            string? fatouratiId = null,
            Guid? parentActorId = null,
            List<Guid>? actorIds = null, // New parameter for multiple ActorIds
            string? sorting = null,
            int maxResultCount = int.MaxValue,
            int skipCount = 0,
            CancellationToken cancellationToken = default);

        Task<List<BillerWithActorDto>> GetBillersByIdsWithActorAsync(
            List<Guid> billerIds,
            CancellationToken cancellationToken = default);

        Task<BillerWithActorDto> GetWithActorAsync(
            Guid billerId,
            CancellationToken cancellationToken = default);

        Task<Guid> GetBillerIdByActorCodeAsync(
            string actorCode,
            CancellationToken cancellationToken = default);

        Task<Dictionary<string, Guid>> GetBillerIdsByActorCodesAsync(
            List<string> actorCodes,
            CancellationToken cancellationToken = default);

        Task<List<BillerWithActorDto>> GetListWithActorAsync(
            string? filterText = null,
            Guid? actorId = null,
            string? businessType = null,
            string? vatNumber = null,
            string? bankAccountNumber = null,
            string? bankName = null,
            string? iban = null,
            string? swift = null,
            decimal? creditLimitMin = null,
            decimal? creditLimitMax = null,
            int? paymentTermsMin = null,
            int? paymentTermsMax = null,
            DateTime? contractStartDateMin = null,
            DateTime? contractStartDateMax = null,
            DateTime? contractEndDateMin = null,
            DateTime? contractEndDateMax = null,
            decimal? commissionRateMin = null,
            decimal? commissionRateMax = null,
            string? riskLevel = null,
            string? kycStatus = null,
            string? fatouratiId = null,
            Guid? parentActorId = null,
            List<Guid>? actorIds = null,
            string? sorting = null,
            int maxResultCount = int.MaxValue,
            int skipCount = 0,
            CancellationToken cancellationToken = default);

        // W3 list-scoping overloads. A Biller is accessible when its ENTITY id is among the caller's
        // operator-derived biller ids (computed from the OPERATOR_BILLER relation) OR its ActorId is a direct
        // anchor: predicate (Biller.Id ∈ billerIds) OR (Biller.ActorId ∈ actorScope). Two leading non-defaulted
        // collections make these unambiguous against the generated overloads at every call site.
        Task<List<Biller>> GetListAsync(
            IReadOnlyCollection<Guid> actorScope,
            IReadOnlyCollection<Guid> billerIds,
            string? filterText = null,
            Guid? actorId = null,
            string? businessType = null,
            string? vatNumber = null,
            string? bankAccountNumber = null,
            string? bankName = null,
            string? iban = null,
            string? swift = null,
            decimal? creditLimitMin = null,
            decimal? creditLimitMax = null,
            int? paymentTermsMin = null,
            int? paymentTermsMax = null,
            DateTime? contractStartDateMin = null,
            DateTime? contractStartDateMax = null,
            DateTime? contractEndDateMin = null,
            DateTime? contractEndDateMax = null,
            decimal? commissionRateMin = null,
            decimal? commissionRateMax = null,
            string? riskLevel = null,
            string? kycStatus = null,
            string? fatouratiId = null,
            Guid? parentActorId = null,
            string? sorting = null,
            int maxResultCount = int.MaxValue,
            int skipCount = 0,
            CancellationToken cancellationToken = default);

        Task<long> GetCountAsync(
            IReadOnlyCollection<Guid> actorScope,
            IReadOnlyCollection<Guid> billerIds,
            string? filterText = null,
            Guid? actorId = null,
            string? businessType = null,
            string? vatNumber = null,
            string? bankAccountNumber = null,
            string? bankName = null,
            string? iban = null,
            string? swift = null,
            decimal? creditLimitMin = null,
            decimal? creditLimitMax = null,
            int? paymentTermsMin = null,
            int? paymentTermsMax = null,
            DateTime? contractStartDateMin = null,
            DateTime? contractStartDateMax = null,
            DateTime? contractEndDateMin = null,
            DateTime? contractEndDateMax = null,
            decimal? commissionRateMin = null,
            decimal? commissionRateMax = null,
            string? riskLevel = null,
            string? kycStatus = null,
            string? fatouratiId = null,
            Guid? parentActorId = null,
            CancellationToken cancellationToken = default);

        // The distinct BILLER-actor ids that are accessible to the caller — the same OR predicate as above,
        // projected to ActorId. Used by GetListWithActorAsync to scope the actor-side (count/page) query so it
        // agrees with the biller-side query on a single accessible set.
        Task<List<Guid>> GetAccessibleBillerActorIdsAsync(
            IReadOnlyCollection<Guid> actorScope,
            IReadOnlyCollection<Guid> billerIds,
            CancellationToken cancellationToken = default);
    }
}