using CMIBills.MerchantConfiguration.Enums;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace CMIBills.MerchantConfiguration.UserActorAssignments
{
    public partial interface IUserActorAssignmentRepository : IRepository<UserActorAssignment, Guid>
    {

        Task DeleteAllAsync(
            string? filterText = null,
            Guid? userId = null,
            Guid? actorId = null,
            ActorType? assignedActorType = null,
            bool? isActive = null,
            Guid? assignedBy = null,
            DateTime? expiresAtMin = null,
            DateTime? expiresAtMax = null,
            string? reason = null,
            CancellationToken cancellationToken = default);
        Task<List<UserActorAssignment>> GetListAsync(
                    string? filterText = null,
                    Guid? userId = null,
                    Guid? actorId = null,
                    ActorType? assignedActorType = null,
                    bool? isActive = null,
                    Guid? assignedBy = null,
                    DateTime? expiresAtMin = null,
                    DateTime? expiresAtMax = null,
                    string? reason = null,
                    string? sorting = null,
                    int maxResultCount = int.MaxValue,
                    int skipCount = 0,
                    CancellationToken cancellationToken = default
                );

        Task<long> GetCountAsync(
            string? filterText = null,
            Guid? userId = null,
            Guid? actorId = null,
            ActorType? assignedActorType = null,
            bool? isActive = null,
            Guid? assignedBy = null,
            DateTime? expiresAtMin = null,
            DateTime? expiresAtMax = null,
            string? reason = null,
            CancellationToken cancellationToken = default);
    }
}