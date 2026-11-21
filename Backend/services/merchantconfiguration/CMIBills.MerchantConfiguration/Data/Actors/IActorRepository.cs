using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace CMIBills.MerchantConfiguration.Actors
{
    public partial interface IActorRepository : IRepository<Actor, Guid>
    {
        Task<List<Actor>> GetListAsync(
            string? filterText = null,
            string? name = null,
            string? code = null,
            string? description = null,
            bool? isActive = null,
            Guid? actorTypeId = null,
            string? sorting = null,
            int maxResultCount = int.MaxValue,
            int skipCount = 0,
            CancellationToken cancellationToken = default
        );

        Task<long> GetCountAsync(
            string? filterText = null,
            string? name = null,
            string? code = null,
            string? description = null,
            bool? isActive = null,
            Guid? actorTypeId = null,
            CancellationToken cancellationToken = default);
    }
}