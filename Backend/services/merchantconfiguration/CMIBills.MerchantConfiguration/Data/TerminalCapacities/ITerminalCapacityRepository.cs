using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace CMIBills.MerchantConfiguration.TerminalCapacities
{
    public partial interface ITerminalCapacityRepository : IRepository<TerminalCapacity, Guid>
    {
        Task<List<TerminalCapacity>> GetListAsync(
            string? filterText = null,
            string? name = null,
            string? description = null,
            string? capacityType = null,
            long? maxValueMin = null,
            long? maxValueMax = null,
            string? unit = null,
            string? measurementMethod = null,
            long? benchmarkValueMin = null,
            long? benchmarkValueMax = null,
            bool? isActive = null,
            string? sorting = null,
            int maxResultCount = int.MaxValue,
            int skipCount = 0,
            CancellationToken cancellationToken = default
        );

        Task<long> GetCountAsync(
            string? filterText = null,
            string? name = null,
            string? description = null,
            string? capacityType = null,
            long? maxValueMin = null,
            long? maxValueMax = null,
            string? unit = null,
            string? measurementMethod = null,
            long? benchmarkValueMin = null,
            long? benchmarkValueMax = null,
            bool? isActive = null,
            CancellationToken cancellationToken = default);
    }
}