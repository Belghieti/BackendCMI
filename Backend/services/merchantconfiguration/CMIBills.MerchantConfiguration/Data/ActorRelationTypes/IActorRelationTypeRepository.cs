using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace CMIBills.MerchantConfiguration.ActorRelationTypes
{
    public partial interface IActorRelationTypeRepository : IRepository<ActorRelationType, Guid>
    {
        Task<List<ActorRelationType>> GetListAsync(
            string? filterText = null,
            string? code = null,
            string? label = null,
            string? description = null,
            bool? isActive = null,
            bool? isBidirectional = null,
            string? sorting = null,
            int maxResultCount = int.MaxValue,
            int skipCount = 0,
            CancellationToken cancellationToken = default
        );

        Task<long> GetCountAsync(
            string? filterText = null,
            string? code = null,
            string? label = null,
            string? description = null,
            bool? isActive = null,
            bool? isBidirectional = null,
            CancellationToken cancellationToken = default);
    }
}