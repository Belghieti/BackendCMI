using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace CMIBills.MerchantConfiguration.FatouratiSystemKeys
{
    public partial interface IFatouratiSystemKeyRepository : IRepository<FatouratiSystemKey, Guid>
    {
        Task<List<FatouratiSystemKey>> GetListAsync(
            string? filterText = null,
            string? aquereurID = null,
            string? typeCanal = null,
            string? modeID = null,
            bool? isActive = null,
            string? sorting = null,
            int maxResultCount = int.MaxValue,
            int skipCount = 0,
            CancellationToken cancellationToken = default);

        Task<long> GetCountAsync(
            string? filterText = null,
            string? aquereurID = null,
            string? typeCanal = null,
            string? modeID = null,
            bool? isActive = null,
            CancellationToken cancellationToken = default);

        Task<FatouratiSystemKey?> FindByTripletAsync(
            string aquereurID,
            string typeCanal,
            string modeID,
            CancellationToken cancellationToken = default);
    }
}
