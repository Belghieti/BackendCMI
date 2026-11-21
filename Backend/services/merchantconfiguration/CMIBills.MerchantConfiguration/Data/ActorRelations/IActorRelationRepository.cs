using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace CMIBills.MerchantConfiguration.ActorRelations
{
    public partial interface IActorRelationRepository : IRepository<ActorRelation, Guid>
    {
        Task<List<ActorRelation>> GetListAsync(
            string? filterText = null,
            Guid? fromActorId = null,
            Guid? toActorId = null,
            Guid? relationTypeId = null,
            bool? isActive = null,
            DateTime? validFromMin = null,
            DateTime? validFromMax = null,
            DateTime? validUntilMin = null,
            DateTime? validUntilMax = null,
            string? sorting = null,
            int maxResultCount = int.MaxValue,
            int skipCount = 0,
            CancellationToken cancellationToken = default
        );

        Task<long> GetCountAsync(
            string? filterText = null,
            Guid? fromActorId = null,
            Guid? toActorId = null,
            Guid? relationTypeId = null,
            bool? isActive = null,
            DateTime? validFromMin = null,
            DateTime? validFromMax = null,
            DateTime? validUntilMin = null,
            DateTime? validUntilMax = null,
            CancellationToken cancellationToken = default);
    }
}