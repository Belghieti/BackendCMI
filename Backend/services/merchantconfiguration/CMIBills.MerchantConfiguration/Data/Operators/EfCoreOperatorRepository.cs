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
    public abstract class EfCoreOperatorRepositoryBase : EfCoreRepository<MerchantConfigurationDbContext, Operator, Guid>
    {
        public EfCoreOperatorRepositoryBase(IDbContextProvider<MerchantConfigurationDbContext> dbContextProvider)
            : base(dbContextProvider)
        {

        }

        public virtual async Task<List<Operator>> GetListAsync(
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
            query = query.OrderBy(string.IsNullOrWhiteSpace(sorting) ? OperatorConsts.GetDefaultSorting(false) : sorting);
            return await query.PageBy(skipCount, maxResultCount).ToListAsync(cancellationToken);
        }

        public virtual async Task<long> GetCountAsync(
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
            return await query.LongCountAsync(GetCancellationToken(cancellationToken));
        }

        protected virtual IQueryable<Operator> ApplyFilter(
            IQueryable<Operator> query,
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
            string? merchantCode = null)
        {
            return query
                    .WhereIf(!string.IsNullOrWhiteSpace(filterText), e => e.ContactEmail!.Contains(filterText!) || e.ContactPhone!.Contains(filterText!) || e.GovernmentLicense!.Contains(filterText!) || e.RegulatoryBody!.Contains(filterText!) || e.OperatingLicense!.Contains(filterText!) || e.CompanySize!.Contains(filterText!) || e.Industry!.Contains(filterText!) || e.Website!.Contains(filterText!) || e.MerchantCode!.Contains(filterText!))
                    .WhereIf(actorId.HasValue, e => e.ActorId == actorId)
                    .WhereIf(!string.IsNullOrWhiteSpace(contactEmail), e => e.ContactEmail.Contains(contactEmail))
                    .WhereIf(!string.IsNullOrWhiteSpace(contactPhone), e => e.ContactPhone.Contains(contactPhone))
                    .WhereIf(operatorTypeId.HasValue, e => e.OperatorTypeId == operatorTypeId)
                    .WhereIf(!string.IsNullOrWhiteSpace(governmentLicense), e => e.GovernmentLicense.Contains(governmentLicense))
                    .WhereIf(!string.IsNullOrWhiteSpace(regulatoryBody), e => e.RegulatoryBody.Contains(regulatoryBody))
                    .WhereIf(!string.IsNullOrWhiteSpace(operatingLicense), e => e.OperatingLicense.Contains(operatingLicense))
                    .WhereIf(licenseExpiryDateMin.HasValue, e => e.LicenseExpiryDate >= licenseExpiryDateMin!.Value)
                    .WhereIf(licenseExpiryDateMax.HasValue, e => e.LicenseExpiryDate <= licenseExpiryDateMax!.Value)
                    .WhereIf(!string.IsNullOrWhiteSpace(companySize), e => e.CompanySize.Contains(companySize))
                    .WhereIf(!string.IsNullOrWhiteSpace(industry), e => e.Industry.Contains(industry))
                    .WhereIf(!string.IsNullOrWhiteSpace(website), e => e.Website.Contains(website))
                    .WhereIf(!string.IsNullOrWhiteSpace(merchantCode), e => e.Website.Contains(merchantCode))
                    .WhereIf(employeeCountMin.HasValue, e => e.EmployeeCount >= employeeCountMin!.Value)
                    .WhereIf(employeeCountMax.HasValue, e => e.EmployeeCount <= employeeCountMax!.Value)
                    .WhereIf(parentCompanyId.HasValue, e => e.ParentCompanyId == parentCompanyId);
        }
    }
}