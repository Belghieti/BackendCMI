using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Dynamic.Core;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;
using CMIBills.MerchantConfiguration.Data;

namespace CMIBills.MerchantConfiguration.Operators
{
    public class EfCoreOperatorRepository : EfCoreOperatorRepositoryBase, IOperatorRepository
    {
        public EfCoreOperatorRepository(IDbContextProvider<MerchantConfigurationDbContext> dbContextProvider)
            : base(dbContextProvider)
        {
        }

        // W3 list-scoping overloads. Reuse the generated ApplyFilter, then push the actor-scope narrowing down as
        // a SQL IN (ActorId ∈ actorScope) so paging/sorting still happen in the database. A null actorScope leaves
        // the query unscoped (WhereIf skips it), so callers can pass a nullable scope uniformly.
        public virtual async Task<List<Operator>> GetListAsync(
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
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter((await GetQueryableAsync()), filterText, actorId, contactEmail, contactPhone, operatorTypeId, governmentLicense, regulatoryBody, operatingLicense, licenseExpiryDateMin, licenseExpiryDateMax, companySize, industry, website, employeeCountMin, employeeCountMax, parentCompanyId, merchantCode);
            query = query.WhereIf(actorScope != null, e => actorScope!.Contains(e.ActorId));
            query = query.OrderBy(string.IsNullOrWhiteSpace(sorting) ? OperatorConsts.GetDefaultSorting(false) : sorting);
            return await query.PageBy(skipCount, maxResultCount).ToListAsync(GetCancellationToken(cancellationToken));
        }

        public virtual async Task<long> GetCountAsync(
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
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter((await GetDbSetAsync()), filterText, actorId, contactEmail, contactPhone, operatorTypeId, governmentLicense, regulatoryBody, operatingLicense, licenseExpiryDateMin, licenseExpiryDateMax, companySize, industry, website, employeeCountMin, employeeCountMax, parentCompanyId, merchantCode);
            query = query.WhereIf(actorScope != null, e => actorScope!.Contains(e.ActorId));
            return await query.LongCountAsync(GetCancellationToken(cancellationToken));
        }
    }
}