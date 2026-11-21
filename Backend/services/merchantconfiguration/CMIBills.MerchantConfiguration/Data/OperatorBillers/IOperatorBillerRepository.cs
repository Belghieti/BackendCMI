using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace CMIBills.MerchantConfiguration.OperatorBillers
{
    public partial interface IOperatorBillerRepository : IRepository<OperatorBiller, Guid>
    {
        Task<List<OperatorBiller>> GetListAsync(
            string? filterText = null,
            Guid? operatorId = null,
            Guid? billerId = null,
            string? relationshipType = null,
            DateTime? startDateMin = null,
            DateTime? startDateMax = null,
            DateTime? endDateMin = null,
            DateTime? endDateMax = null,
            bool? isActive = null,
            string? sorting = null,
            int maxResultCount = int.MaxValue,
            int skipCount = 0,
            CancellationToken cancellationToken = default
        );

        Task<long> GetCountAsync(
            string? filterText = null,
            Guid? operatorId = null,
            Guid? billerId = null,
            string? relationshipType = null,
            DateTime? startDateMin = null,
            DateTime? startDateMax = null,
            DateTime? endDateMin = null,
            DateTime? endDateMax = null,
            bool? isActive = null,
            CancellationToken cancellationToken = default);
    }
}