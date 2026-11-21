using CMIBills.MerchantConfiguration.ActorMenuLines;
using CMIBills.MerchantConfiguration.Enums;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace CMIBills.MerchantConfiguration.ActorMenuLines
{
    public partial interface IActorMenuLineRepository : IRepository<ActorMenuLine, Guid>
    {
        Task<List<ActorMenuLine>> GetListAsync(
            string? filterText = null,
            Guid? actorId = null,
            int? menuLineId = null,
            bool? isEnabled = null,
            ActorType? actorType = null,
            Guid? actorTypeId = null,
            string? sorting = null,
            int maxResultCount = int.MaxValue,
            int skipCount = 0,
            CancellationToken cancellationToken = default);

        Task<long> GetCountAsync(
            string? filterText = null,
            Guid? actorId = null,
            int? menuLineId = null,
            bool? isEnabled = null,
            ActorType? actorType = null,
            Guid? actorTypeId = null,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// The explicit override rows stored for a single actor (the sparse grain the resolver caches).
        /// </summary>
        Task<List<ActorMenuLine>> GetOverridesByActorAsync(
            Guid actorId,
            CancellationToken cancellationToken = default);
    }
}
