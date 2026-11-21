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

namespace CMIBills.MerchantConfiguration.TerminalBrands
{
    public abstract class EfCoreTerminalBrandRepositoryBase : EfCoreRepository<MerchantConfigurationDbContext, TerminalBrand, Guid>
    {
        public EfCoreTerminalBrandRepositoryBase(IDbContextProvider<MerchantConfigurationDbContext> dbContextProvider)
            : base(dbContextProvider)
        {

        }

        public virtual async Task<List<TerminalBrand>> GetListAsync(
            string? filterText = null,
            string? name = null,
            string? manufacturer = null,
            string? country = null,
            string? website = null,
            string? supportEmail = null,
            string? supportPhone = null,
            bool? isActive = null,
            string? certificationLevel = null,
            int? warrantyPeriodMin = null,
            int? warrantyPeriodMax = null,
            string? sorting = null,
            int maxResultCount = int.MaxValue,
            int skipCount = 0,
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter((await GetQueryableAsync()), filterText, name, manufacturer, country, website, supportEmail, supportPhone, isActive, certificationLevel, warrantyPeriodMin, warrantyPeriodMax);
            query = query.OrderBy(string.IsNullOrWhiteSpace(sorting) ? TerminalBrandConsts.GetDefaultSorting(false) : sorting);
            return await query.PageBy(skipCount, maxResultCount).ToListAsync(cancellationToken);
        }

        public virtual async Task<long> GetCountAsync(
            string? filterText = null,
            string? name = null,
            string? manufacturer = null,
            string? country = null,
            string? website = null,
            string? supportEmail = null,
            string? supportPhone = null,
            bool? isActive = null,
            string? certificationLevel = null,
            int? warrantyPeriodMin = null,
            int? warrantyPeriodMax = null,
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter((await GetDbSetAsync()), filterText, name, manufacturer, country, website, supportEmail, supportPhone, isActive, certificationLevel, warrantyPeriodMin, warrantyPeriodMax);
            return await query.LongCountAsync(GetCancellationToken(cancellationToken));
        }

        protected virtual IQueryable<TerminalBrand> ApplyFilter(
            IQueryable<TerminalBrand> query,
            string? filterText = null,
            string? name = null,
            string? manufacturer = null,
            string? country = null,
            string? website = null,
            string? supportEmail = null,
            string? supportPhone = null,
            bool? isActive = null,
            string? certificationLevel = null,
            int? warrantyPeriodMin = null,
            int? warrantyPeriodMax = null)
        {
            return query
                    .WhereIf(!string.IsNullOrWhiteSpace(filterText), e => e.Name!.Contains(filterText!) || e.Manufacturer!.Contains(filterText!) || e.Country!.Contains(filterText!) || e.Website!.Contains(filterText!) || e.SupportEmail!.Contains(filterText!) || e.SupportPhone!.Contains(filterText!) || e.CertificationLevel!.Contains(filterText!))
                    .WhereIf(!string.IsNullOrWhiteSpace(name), e => e.Name.Contains(name))
                    .WhereIf(!string.IsNullOrWhiteSpace(manufacturer), e => e.Manufacturer.Contains(manufacturer))
                    .WhereIf(!string.IsNullOrWhiteSpace(country), e => e.Country.Contains(country))
                    .WhereIf(!string.IsNullOrWhiteSpace(website), e => e.Website.Contains(website))
                    .WhereIf(!string.IsNullOrWhiteSpace(supportEmail), e => e.SupportEmail.Contains(supportEmail))
                    .WhereIf(!string.IsNullOrWhiteSpace(supportPhone), e => e.SupportPhone.Contains(supportPhone))
                    .WhereIf(isActive.HasValue, e => e.IsActive == isActive)
                    .WhereIf(!string.IsNullOrWhiteSpace(certificationLevel), e => e.CertificationLevel.Contains(certificationLevel))
                    .WhereIf(warrantyPeriodMin.HasValue, e => e.WarrantyPeriod >= warrantyPeriodMin!.Value)
                    .WhereIf(warrantyPeriodMax.HasValue, e => e.WarrantyPeriod <= warrantyPeriodMax!.Value);
        }
    }
}