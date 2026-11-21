using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace CMIBills.MerchantConfiguration.Bills
{
    public partial interface IBillRepository : IRepository<Bill, Guid>
    {
        Task<List<Bill>> GetListAsync(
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
            CancellationToken cancellationToken = default
        );

        Task<long> GetCountAsync(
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