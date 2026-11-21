using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace CMIBills.MerchantConfiguration.TerminalBrands
{
    public partial interface ITerminalBrandRepository : IRepository<TerminalBrand, Guid>
    {
        Task<List<TerminalBrand>> GetListAsync(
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
            CancellationToken cancellationToken = default
        );

        Task<long> GetCountAsync(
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
            CancellationToken cancellationToken = default);
    }
}