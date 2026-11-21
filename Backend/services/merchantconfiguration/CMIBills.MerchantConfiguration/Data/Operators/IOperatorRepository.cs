using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace CMIBills.MerchantConfiguration.Operators
{
    public partial interface IOperatorRepository : IRepository<Operator, Guid>
    {
        Task<List<Operator>> GetListAsync(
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
            CancellationToken cancellationToken = default
        );

        Task<long> GetCountAsync(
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